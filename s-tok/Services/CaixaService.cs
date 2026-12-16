using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Models.Enums;
using s_tok.Rules.Caixa;

namespace s_tok.Services;

/// <summary>
/// Orquestra abertura, fechamento e movimentações das sessões de caixa.
/// As páginas devem chamar este serviço, nunca persistir operações diretamente.
/// </summary>
public sealed class CaixaService
{
    private readonly S_tokDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RegraMovimentacaoCaixa _regraMovimentacao;
    private readonly RegraAberturaFechamentoCaixa _regraAberturaFechamento;

    public CaixaService(
        S_tokDbContext context,
        UserManager<IdentityUser> userManager,
        RegraMovimentacaoCaixa regraMovimentacao,
        RegraAberturaFechamentoCaixa regraAberturaFechamento)
    {
        _context = context;
        _userManager = userManager;
        _regraMovimentacao = regraMovimentacao;
        _regraAberturaFechamento = regraAberturaFechamento;
    }

    public async Task<ResultadoOperacao<int>> AbrirCaixaAsync(
        int pontoVendaId,
        decimal saldoAnteriorConferido,
        decimal valorFundoEntregue,
        decimal valorFundoConferido,
        string responsavelEntregaIdentityUserId,
        string? motivoDivergencia,
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            return ResultadoOperacao<int>.Falhou(
                "Não foi possível identificar o operador responsável.");

        var operador = await _userManager.FindByIdAsync(identityUserId);
        if (operador is null)
            return ResultadoOperacao<int>.Falhou("Operador não encontrado.");

        var vinculo = await ObterVinculoEquipeAsync(identityUserId, cancellationToken);
        if (vinculo is null || !vinculo.LojaId.HasValue)
            return ResultadoOperacao<int>.Falhou(
                "O operador não possui vínculo ativo com uma loja.");

        if (string.IsNullOrWhiteSpace(responsavelEntregaIdentityUserId))
            return ResultadoOperacao<int>.Falhou(
                "Selecione quem entregou o fundo.");

        var responsavelEntrega = await _userManager.FindByIdAsync(
            responsavelEntregaIdentityUserId);

        if (responsavelEntrega is null)
            return ResultadoOperacao<int>.Falhou(
                "Selecione um responsável válido pela entrega do fundo.");

        var responsavelAutorizado =
            await _userManager.IsInRoleAsync(responsavelEntrega, "Admin")
            || await _userManager.IsInRoleAsync(responsavelEntrega, "SuperAdmin");

        if (!responsavelAutorizado)
            return ResultadoOperacao<int>.Falhou(
                "O responsável pela entrega deve possuir perfil Admin ou SuperAdmin.");

        if (pontoVendaId <= 0
            || saldoAnteriorConferido < 0
            || valorFundoEntregue < 0
            || valorFundoConferido < 0)
            return ResultadoOperacao<int>.Falhou(
                "Informe um PDV e valores de conferência válidos.");

        var valores = new[]
        {
            saldoAnteriorConferido,
            valorFundoEntregue,
            valorFundoConferido
        };

        if (valores.Any(x => x != decimal.Round(
            x, 2, MidpointRounding.AwayFromZero)))
            return ResultadoOperacao<int>.Falhou(
                "Os valores da abertura devem possuir no máximo duas casas decimais.");

        await using var transacao = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var pontoVenda = await _context.PontosVenda
            .SingleOrDefaultAsync(x =>
                x.Id == pontoVendaId
                && x.LojaId == vinculo.LojaId.Value
                && x.Ativo,
                cancellationToken);

        if (pontoVenda is null)
            return ResultadoOperacao<int>.Falhou(
                "O PDV selecionado não existe, está inativo ou não pertence à sua loja.");

        var jaExisteSessaoDoOperador = await _context.CaixaSessoes
            .AnyAsync(x => x.EquipeId == vinculo.EquipeId
                && !x.FechadoEm.HasValue, cancellationToken);

        if (jaExisteSessaoDoOperador)
            return ResultadoOperacao<int>.Falhou(
                "Você já possui uma sessão de caixa aberta.");

        var jaExisteSessaoNoPdv = await _context.CaixaSessoes
            .AnyAsync(x => x.PontoVendaId == pontoVendaId
                && !x.FechadoEm.HasValue, cancellationToken);

        if (jaExisteSessaoNoPdv)
            return ResultadoOperacao<int>.Falhou(
                "Este PDV já possui uma sessão aberta por outro operador.");

        var ultimaSessao = await _context.CaixaSessoes
            .AsNoTracking()
            .Where(x => x.PontoVendaId == pontoVendaId
                && x.FechadoEm.HasValue)
            .OrderByDescending(x => x.FechadoEm)
            .ThenByDescending(x => x.Id)
            .Select(x => new
            {
                x.ValorFechamento,
                x.SaldoEsperadoFechamento
            })
            .FirstOrDefaultAsync(cancellationToken);

        // O valor contado no fechamento representa o dinheiro físico que
        // permaneceu na gaveta. O saldo calculado é apenas fallback histórico.
        var saldoAnteriorEsperado = ultimaSessao is null
            ? 0m
            : ultimaSessao.ValorFechamento
                ?? ultimaSessao.SaldoEsperadoFechamento
                ?? 0m;

        var diferencaSaldoAnterior =
            saldoAnteriorConferido - saldoAnteriorEsperado;
        var diferencaFundo = valorFundoConferido - valorFundoEntregue;

        if ((diferencaSaldoAnterior != 0 || diferencaFundo != 0)
            && string.IsNullOrWhiteSpace(motivoDivergencia))
            return ResultadoOperacao<int>.Falhou(
                "Informe a justificativa para a divergência encontrada na abertura.");

        if (motivoDivergencia?.Trim().Length is > 250)
            return ResultadoOperacao<int>.Falhou(
                "A justificativa deve possuir no máximo 250 caracteres.");

        var agora = DateTime.UtcNow;
        var valorInicialTotal = decimal.Round(
            saldoAnteriorConferido + valorFundoConferido,
            2,
            MidpointRounding.AwayFromZero);

        var sessao = new CaixaSessao
        {
            LojaId = vinculo.LojaId.Value,
            EquipeId = vinculo.EquipeId,
            PontoVendaId = pontoVendaId,
            AbertoEm = agora,
            ValorAbertura = valorInicialTotal,
            SaldoAnteriorEsperado = decimal.Round(
                saldoAnteriorEsperado, 2, MidpointRounding.AwayFromZero),
            SaldoAnteriorConferido = decimal.Round(
                saldoAnteriorConferido, 2, MidpointRounding.AwayFromZero),
            ValorFundoEntregue = decimal.Round(
                valorFundoEntregue, 2, MidpointRounding.AwayFromZero),
            ValorFundoConferido = decimal.Round(
                valorFundoConferido, 2, MidpointRounding.AwayFromZero),
            ResponsavelEntregaIdentityUserId = responsavelEntrega.Id,
            FundoEntregueEm = agora,
            MotivoDivergenciaAbertura = string.IsNullOrWhiteSpace(motivoDivergencia)
                ? null
                : motivoDivergencia.Trim(),
            AbertoPorIdentityUserId = identityUserId
        };

        _context.CaixaSessoes.Add(sessao);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await transacao.CommitAsync(cancellationToken);
            return ResultadoOperacao<int>.Concluida(sessao.Id);
        }
        catch (DbUpdateException)
        {
            return ResultadoOperacao<int>.Falhou(
                "Não foi possível abrir o caixa. Verifique se o operador ou o PDV já possui uma sessão aberta.");
        }
    }

    public async Task<ResultadoOperacao<bool>> FecharCaixaAsync(
        int caixaSessaoId,
        decimal valorContado,
        string? motivoFechamento,
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            return ResultadoOperacao<bool>.Falhou(
                "Não foi possível identificar o usuário responsável.");

        var usuario = await _userManager.FindByIdAsync(identityUserId);
        if (usuario is null)
            return ResultadoOperacao<bool>.Falhou("Usuário responsável não encontrado.");

        var vinculo = await ObterVinculoEquipeAsync(identityUserId, cancellationToken);
        if (vinculo is null)
            return ResultadoOperacao<bool>.Falhou(
                "O usuário não possui vínculo ativo com uma equipe.");

        await using var transacao = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var sessao = await _context.CaixaSessoes
            .Include(x => x.Movimentacoes)
            .SingleOrDefaultAsync(x => x.Id == caixaSessaoId, cancellationToken);

        if (sessao is null)
            return ResultadoOperacao<bool>.Falhou("Sessão de caixa não encontrada.");

        if (sessao.EquipeId != vinculo.EquipeId)
            return ResultadoOperacao<bool>.Falhou(
                "Você não tem permissão para fechar a sessão de outro operador.");

        var saldoEsperado = CalcularSaldo(sessao);
        var validacao = _regraAberturaFechamento.ValidarFechamento(
            sessao, valorContado, motivoFechamento, saldoEsperado);

        if (!validacao.Permitido)
            return ResultadoOperacao<bool>.Falhou(
                validacao.Motivo ?? "Não foi possível fechar o caixa.");

        sessao.FechadoEm = DateTime.UtcNow;
        sessao.ValorFechamento = decimal.Round(
            valorContado, 2, MidpointRounding.AwayFromZero);
        sessao.SaldoEsperadoFechamento = saldoEsperado;
        sessao.DiferencaFechamento = sessao.ValorFechamento - saldoEsperado;
        sessao.MotivoFechamento = string.IsNullOrWhiteSpace(motivoFechamento)
            ? null
            : motivoFechamento.Trim();
        sessao.FechadoPorIdentityUserId = identityUserId;

        await _context.SaveChangesAsync(cancellationToken);
        await transacao.CommitAsync(cancellationToken);

        return ResultadoOperacao<bool>.Concluida(true);
    }

    public async Task<ResultadoOperacao<int>> RegistrarMovimentacaoAsync(
        int caixaSessaoId,
        TipoMovimentacaoCaixa tipo,
        decimal valor,
        string motivo,
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            return ResultadoOperacao<int>.Falhou(
                "Não foi possível identificar o usuário responsável.");

        var usuario = await _userManager.FindByIdAsync(identityUserId);
        if (usuario is null)
            return ResultadoOperacao<int>.Falhou("Usuário responsável não encontrado.");

        var vinculo = await ObterVinculoEquipeAsync(identityUserId, cancellationToken);
        if (vinculo is null)
            return ResultadoOperacao<int>.Falhou(
                "O usuário não possui vínculo ativo com uma equipe.");

        var roles = await _userManager.GetRolesAsync(usuario);
        var possuiPermissaoDeAjuste = roles.Contains("SuperAdmin")
            || roles.Contains("Admin");

        // Serializa a leitura do saldo e a gravação para evitar que duas
        // sangrias concorrentes utilizem o mesmo saldo anterior.
        await using var transacao = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var sessao = await _context.CaixaSessoes
            .Include(x => x.Movimentacoes)
            .SingleOrDefaultAsync(x => x.Id == caixaSessaoId, cancellationToken);

        if (sessao is null)
            return ResultadoOperacao<int>.Falhou("Sessão de caixa não encontrada.");

        if (sessao.EquipeId != vinculo.EquipeId)
            return ResultadoOperacao<int>.Falhou(
                "A sessão de caixa não pertence ao operador autenticado.");

        var saldoDisponivel = CalcularSaldo(sessao);
        var validacao = _regraMovimentacao.Validar(
            sessao, tipo, valor, motivo, saldoDisponivel, possuiPermissaoDeAjuste);

        if (!validacao.Permitido)
            return ResultadoOperacao<int>.Falhou(
                validacao.Motivo ?? "Movimentação não permitida.");

        var movimentacao = new MovimentacaoCaixa
        {
            CaixaSessaoId = sessao.Id,
            Tipo = tipo,
            Valor = decimal.Round(valor, 2, MidpointRounding.AwayFromZero),
            Motivo = motivo.Trim(),
            DataHora = DateTime.UtcNow,
            ResponsavelIdentityUserId = identityUserId
        };

        _context.MovimentacoesCaixa.Add(movimentacao);
        await _context.SaveChangesAsync(cancellationToken);
        await transacao.CommitAsync(cancellationToken);

        return ResultadoOperacao<int>.Concluida(movimentacao.Id);
    }

    private async Task<VinculoEquipeCaixa?> ObterVinculoEquipeAsync(
        string identityUserId,
        CancellationToken cancellationToken)
    {
        var pessoaId = await _context.Usuarios
            .AsNoTracking()
            .Where(x => x.IdentityUserId == identityUserId)
            .Select(x => x.PessoaId)
            .SingleOrDefaultAsync(cancellationToken);

        if (!pessoaId.HasValue)
            return null;

        return await _context.Equipe
            .AsNoTracking()
            .Where(x => x.PessoaId == pessoaId.Value && x.Ativo)
            .Select(x => new VinculoEquipeCaixa(x.Id, x.LojaId))
            .SingleOrDefaultAsync(cancellationToken);
    }

    private static decimal CalcularSaldo(CaixaSessao sessao)
    {
        var saldo = sessao.ValorAbertura;

        foreach (var movimentacao in sessao.Movimentacoes)
        {
            saldo += movimentacao.Tipo switch
            {
                TipoMovimentacaoCaixa.Suprimento => movimentacao.Valor,
                TipoMovimentacaoCaixa.Venda => movimentacao.Valor,
                TipoMovimentacaoCaixa.AjusteEntrada => movimentacao.Valor,
                TipoMovimentacaoCaixa.Sangria => -movimentacao.Valor,
                TipoMovimentacaoCaixa.Devolucao => -movimentacao.Valor,
                TipoMovimentacaoCaixa.AjusteSaida => -movimentacao.Valor,
                _ => 0m
            };
        }

        return decimal.Round(saldo, 2, MidpointRounding.AwayFromZero);
    }

    private sealed record VinculoEquipeCaixa(int EquipeId, int? LojaId);
}