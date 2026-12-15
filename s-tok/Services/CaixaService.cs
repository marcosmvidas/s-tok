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
        decimal valorAbertura,
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            return ResultadoOperacao<int>.Falhou(
                "Não foi possível identificar o usuário responsável.");

        var usuario = await _userManager.FindByIdAsync(identityUserId);
        if (usuario is null)
            return ResultadoOperacao<int>.Falhou("Usuário responsável não encontrado.");

        var validacao = _regraAberturaFechamento.ValidarAbertura(valorAbertura);
        if (!validacao.Permitido)
            return ResultadoOperacao<int>.Falhou(
                validacao.Motivo ?? "Valor de abertura inválido.");

        var vinculo = await ObterVinculoEquipeAsync(identityUserId, cancellationToken);
        if (vinculo is null)
            return ResultadoOperacao<int>.Falhou(
                "O usuário não possui vínculo ativo com uma equipe.");

        if (!vinculo.LojaId.HasValue)
            return ResultadoOperacao<int>.Falhou(
                "A equipe não está vinculada a uma loja.");

        var lojaAtiva = await _context.Lojas
            .AsNoTracking()
            .AnyAsync(x => x.Id == vinculo.LojaId.Value && x.Ativa, cancellationToken);

        if (!lojaAtiva)
            return ResultadoOperacao<int>.Falhou(
                "A loja vinculada à equipe não está ativa.");

        // A transação serializável e o índice único filtrado protegem contra
        // duas aberturas concorrentes para o mesmo operador.
        await using var transacao = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var jaExisteSessaoAberta = await _context.CaixaSessoes
            .AnyAsync(x => x.EquipeId == vinculo.EquipeId && !x.FechadoEm.HasValue,
                cancellationToken);

        if (jaExisteSessaoAberta)
            return ResultadoOperacao<int>.Falhou(
                "Você já possui uma sessão de caixa aberta.");

        var sessao = new CaixaSessao
        {
            LojaId = vinculo.LojaId.Value,
            EquipeId = vinculo.EquipeId,
            AbertoEm = DateTime.UtcNow,
            ValorAbertura = decimal.Round(
                valorAbertura, 2, MidpointRounding.AwayFromZero),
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
                "Não foi possível abrir o caixa. Verifique se já existe uma sessão aberta.");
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