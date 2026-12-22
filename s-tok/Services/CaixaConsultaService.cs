using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Services;

/// <summary>
/// Centraliza consultas de leitura utilizadas pelos fluxos de caixa.
/// Compartilha o DbContext scoped da aplicação; não inicia transações nem
/// altera dados, preservando a unidade transacional do CaixaService.
/// </summary>
public sealed class CaixaConsultaService
{
    private readonly S_tokDbContext _context;

    public CaixaConsultaService(S_tokDbContext context)
    {
        _context = context;
    }

    public Task<OperadorCaixaConsulta?> ObterOperadorAtivoAsync(
        int equipeId,
        CancellationToken cancellationToken = default)
    {
        return _context.Equipe
            .AsNoTracking()
            .Where(x => x.Id == equipeId && x.Ativo)
            .Select(x => new OperadorCaixaConsulta(
                x.Id,
                x.LojaId,
                x.Pessoa.Usuario != null
                    ? x.Pessoa.Usuario.IdentityUserId
                    : null))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<VinculoEquipeCaixaConsulta?> ObterVinculoEquipeAtivoAsync(
        string identityUserId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            return null;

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
            .Select(x => new VinculoEquipeCaixaConsulta(x.Id, x.LojaId))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<decimal> ObterSaldoReferenciaUltimaSessaoAsync(
        int pontoVendaId,
        CancellationToken cancellationToken = default)
    {
        var ultimaSessao = await _context.CaixaSessoes
            .AsNoTracking()
            .Where(x => x.PontoVendaId == pontoVendaId && x.FechadoEm.HasValue)
            .OrderByDescending(x => x.FechadoEm)
            .ThenByDescending(x => x.Id)
            .Select(x => new
            {
                x.SaldoRemanescenteGaveta,
                x.ValorFechamento,
                x.SaldoEsperadoFechamento
            })
            .FirstOrDefaultAsync(cancellationToken);

        return ultimaSessao is null
            ? 0m
            : ultimaSessao.SaldoRemanescenteGaveta
                ?? ultimaSessao.ValorFechamento
                ?? ultimaSessao.SaldoEsperadoFechamento
                ?? 0m;
    }
}

/// <summary>Dados mínimos do operador necessários à abertura administrativa.</summary>
public sealed record OperadorCaixaConsulta(int Id, int? LojaId, string? IdentityUserId);

/// <summary>Vínculo ativo de uma pessoa da equipe com uma loja.</summary>
public sealed record VinculoEquipeCaixaConsulta(int EquipeId, int? LojaId);
