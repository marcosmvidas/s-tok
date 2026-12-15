using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Models.Enums;
using s_tok.Rules.Caixa;

namespace s_tok.Services;

/// <summary>
/// Orquestra as operações de movimentação do caixa.
/// As páginas devem chamar este serviço, nunca persistir movimentações diretamente.
/// </summary>
public sealed class CaixaService
{
    private readonly S_tokDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly RegraMovimentacaoCaixa _regra;

    public CaixaService(
        S_tokDbContext context,
        UserManager<IdentityUser> userManager,
        RegraMovimentacaoCaixa regra)
    {
        _context = context;
        _userManager = userManager;
        _regra = regra;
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
            return ResultadoOperacao<int>.Falhou(
                "Usuário responsável não encontrado.");

        var usuarioEquipe = await _context.Usuarios
            .AsNoTracking()
            .Where(x => x.IdentityUserId == identityUserId)
            .Select(x => new { x.PessoaId })
            .SingleOrDefaultAsync(cancellationToken);

        if (usuarioEquipe is null || !usuarioEquipe.PessoaId.HasValue)
            return ResultadoOperacao<int>.Falhou(
                "O usuário não está vinculado a uma pessoa da equipe.");

        var equipe = await _context.Equipe
            .AsNoTracking()
            .Where(x => x.PessoaId == usuarioEquipe.PessoaId.Value)
            .Select(x => new { x.Id, x.Ativo })
            .SingleOrDefaultAsync(cancellationToken);

        if (equipe is null || !equipe.Ativo)
            return ResultadoOperacao<int>.Falhou(
                "O usuário não possui vínculo ativo com a equipe.");

        var sessao = await _context.CaixaSessoes
            .Include(x => x.Movimentacoes)
            .SingleOrDefaultAsync(
                x => x.Id == caixaSessaoId,
                cancellationToken);

        if (sessao is null)
            return ResultadoOperacao<int>.Falhou(
                "Sessão de caixa não encontrada.");

        if (sessao.EquipeId != equipe.Id)
            return ResultadoOperacao<int>.Falhou(
                "A sessão de caixa não pertence ao operador autenticado.");

        var roles = await _userManager.GetRolesAsync(usuario);
        var possuiPermissaoDeAjuste = roles.Contains("SuperAdmin")
            || roles.Contains("Admin");

        var saldoDisponivel = CalcularSaldo(sessao);
        var validacao = _regra.Validar(
            sessao,
            tipo,
            valor,
            motivo,
            saldoDisponivel,
            possuiPermissaoDeAjuste);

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

        // Uma única inclusão é persistida em uma operação SaveChanges atômica.
        await _context.SaveChangesAsync(cancellationToken);

        return ResultadoOperacao<int>.Concluida(movimentacao.Id);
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

        return saldo;
    }
}
