using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Models.Enums;

namespace s_tok.Pages.Caixa;

[Authorize(Roles = "SuperAdmin,Admin")]
public class PainelModel : PageModel
{
    private readonly S_tokDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public PainelModel(
        S_tokDbContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public bool AcessoValido { get; private set; }
    public string Mensagem { get; private set; } = string.Empty;
    public List<PontoVendaPainelItem> PontosVenda { get; private set; } = [];
    public int TotalPontos => PontosVenda.Count;
    public int TotalAbertos => PontosVenda.Count(x => x.PossuiSessaoAberta);
    public int TotalDisponiveis => TotalPontos - TotalAbertos;

    public async Task OnGetAsync()
    {
        var identityUserId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(identityUserId))
            return;

        int? lojaPermitidaId = null;

        if (!User.IsInRole("SuperAdmin"))
        {
            var pessoaId = await _context.Usuarios
                .AsNoTracking()
                .Where(x => x.IdentityUserId == identityUserId)
                .Select(x => x.PessoaId)
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            if (!pessoaId.HasValue)
            {
                Mensagem = "Seu usuário não possui vínculo com uma pessoa cadastrada.";
                return;
            }

            var vinculo = await _context.Equipe
                .AsNoTracking()
                .Where(x => x.PessoaId == pessoaId.Value && x.Ativo)
                .Select(x => new
                {
                    x.LojaId,
                    LojaAtiva = x.Loja != null && x.Loja.Ativa
                })
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            if (vinculo is null || !vinculo.LojaId.HasValue || !vinculo.LojaAtiva)
            {
                Mensagem = "Seu usuário não está vinculado a uma loja ativa.";
                return;
            }

            lojaPermitidaId = vinculo.LojaId.Value;
        }

        var consultaPontos = _context.PontosVenda
            .AsNoTracking()
            .Where(x => x.Ativo && x.Loja.Ativa);

        if (lojaPermitidaId.HasValue)
            consultaPontos = consultaPontos.Where(x => x.LojaId == lojaPermitidaId.Value);

        var pontos = await consultaPontos
            .OrderBy(x => x.Loja.Nome)
            .ThenBy(x => x.Codigo)
            .Select(x => new
            {
                x.Id,
                x.Codigo,
                x.Nome,
                Loja = x.Loja.Nome
            })
            .ToListAsync(HttpContext.RequestAborted);

        AcessoValido = true;

        if (pontos.Count == 0)
            return;

        var pontoIds = pontos.Select(x => x.Id).ToList();

        var sessoesAbertas = await _context.CaixaSessoes
            .AsNoTracking()
            .Where(x => x.PontoVendaId.HasValue
                && pontoIds.Contains(x.PontoVendaId.Value)
                && !x.FechadoEm.HasValue)
            .Include(x => x.Equipe)
                .ThenInclude(x => x!.Pessoa)
            .Include(x => x.Movimentacoes)
            .ToListAsync(HttpContext.RequestAborted);

        var sessoesPorPonto = sessoesAbertas
            .Where(x => x.PontoVendaId.HasValue)
            .ToDictionary(x => x.PontoVendaId!.Value);

        var ultimasSessoesFechadas = await _context.CaixaSessoes
            .AsNoTracking()
            .Where(x => x.PontoVendaId.HasValue
                && pontoIds.Contains(x.PontoVendaId.Value)
                && x.FechadoEm.HasValue)
            .Include(x => x.Equipe)
                .ThenInclude(x => x!.Pessoa)
            .OrderByDescending(x => x.FechadoEm)
            .ToListAsync(HttpContext.RequestAborted);

        var ultimaSessaoFechadaPorPonto = ultimasSessoesFechadas
            .Where(x => x.PontoVendaId.HasValue)
            .GroupBy(x => x.PontoVendaId!.Value)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.First());

        PontosVenda = pontos.Select(ponto =>
        {
            sessoesPorPonto.TryGetValue(ponto.Id, out var sessaoAberta);
            ultimaSessaoFechadaPorPonto.TryGetValue(ponto.Id, out var ultimaSessaoFechada);

            var sessaoReferencia = sessaoAberta ?? ultimaSessaoFechada;
            var saldoNaGaveta = sessaoAberta is not null
                ? CalcularSaldo(sessaoAberta)
                : ultimaSessaoFechada?.SaldoRemanescenteGaveta
                    ?? ultimaSessaoFechada?.ValorFechamento
                    ?? ultimaSessaoFechada?.SaldoEsperadoFechamento
                    ?? 0m;

            return new PontoVendaPainelItem
            {
                PontoVendaId = ponto.Id,
                CaixaSessaoId = sessaoAberta?.Id,
                Codigo = ponto.Codigo,
                Nome = ponto.Nome,
                Loja = ponto.Loja,
                PossuiSessaoAberta = sessaoAberta is not null,
                NomeOperador = sessaoReferencia?.Equipe?.Pessoa?.Nome ?? string.Empty,
                AbertoEm = sessaoReferencia?.AbertoEm,
                SaldoNaGaveta = saldoNaGaveta
            };
        }).ToList();
    }

    private static decimal CalcularSaldo(CaixaSessao sessao)
    {
        var saldo = sessao.ValorAbertura;

        foreach (var movimentacao in sessao.Movimentacoes)
        {
            saldo += movimentacao.Tipo switch
            {
                TipoMovimentacaoCaixa.Suprimento
                    or TipoMovimentacaoCaixa.Venda
                    or TipoMovimentacaoCaixa.AjusteEntrada => movimentacao.Valor,

                TipoMovimentacaoCaixa.Sangria
                    or TipoMovimentacaoCaixa.Devolucao
                    or TipoMovimentacaoCaixa.AjusteSaida => -movimentacao.Valor,

                _ => 0m
            };
        }

        return decimal.Round(saldo, 2, MidpointRounding.AwayFromZero);
    }

    public sealed class PontoVendaPainelItem
    {
        public int PontoVendaId { get; set; }
        public int? CaixaSessaoId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string Loja { get; set; } = string.Empty;
        public bool PossuiSessaoAberta { get; set; }
        public string NomeOperador { get; set; } = string.Empty;
        public DateTime? AbertoEm { get; set; }
        public decimal SaldoNaGaveta { get; set; }
    }
}
