using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Models.Enums;
using s_tok.Services;

namespace s_tok.Pages.Caixa;

[Authorize(Roles = "SuperAdmin,Admin")]
public class FechamentoModel : PageModel
{
    private readonly S_tokDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly CaixaService _caixaService;

    public FechamentoModel(
        S_tokDbContext context,
        UserManager<IdentityUser> userManager,
        CaixaService caixaService)
    {
        _context = context;
        _userManager = userManager;
        _caixaService = caixaService;
    }

    [BindProperty]
    public EntradaFechamento Entrada { get; set; } = new();

    public SessaoFechamentoItem? Sessao { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var carregamento = await CarregarSessaoAsync(id);
        if (carregamento != null)
            return carregamento;

        Entrada.CaixaSessaoId = id;
        return Page();
    }

    public async Task<IActionResult> OnPostFecharAsync(int id)
    {
        Entrada.CaixaSessaoId = id;

        if (!ModelState.IsValid)
        {
            var carregamento = await CarregarSessaoAsync(id);
            return carregamento ?? Page();
        }

        var identityUserId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Challenge();

        var resultado = await _caixaService.FecharCaixaAsync(
            id,
            Entrada.ValorContado,
            Entrada.ValorRetirado,
            Entrada.MotivoFechamento,
            Entrada.MotivoRetirada,
            identityUserId,
            HttpContext.RequestAborted);

        if (!resultado.Sucesso)
        {
            ModelState.AddModelError(string.Empty,
                resultado.Erro ?? "Não foi possível fechar o caixa.");
            var carregamento = await CarregarSessaoAsync(id);
            return carregamento ?? Page();
        }

        TempData["Sucesso"] = "Caixa fechado e conferência registrada com sucesso.";
        return RedirectToPage("/Caixa/Painel");
    }

    private async Task<IActionResult?> CarregarSessaoAsync(int id)
    {
        var identityUserId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Challenge();

        var usuario = await _userManager.FindByIdAsync(identityUserId);
        if (usuario is null)
            return Forbid();

        var ehSuperAdmin = await _userManager.IsInRoleAsync(usuario, "SuperAdmin");
        var ehAdmin = await _userManager.IsInRoleAsync(usuario, "Admin");
        if (!ehSuperAdmin && !ehAdmin)
            return Forbid();

        var consulta = _context.CaixaSessoes
            .AsNoTracking()
            .Include(x => x.Loja)
            .Include(x => x.PontoVenda)
            .Include(x => x.Equipe)
                .ThenInclude(x => x!.Pessoa)
            .Include(x => x.Movimentacoes)
            .Where(x => x.Id == id);

        if (!ehSuperAdmin)
        {
            var pessoaId = await _context.Usuarios
                .AsNoTracking()
                .Where(x => x.IdentityUserId == identityUserId)
                .Select(x => x.PessoaId)
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            if (!pessoaId.HasValue)
                return Forbid();

            var lojaId = await _context.Equipe
                .AsNoTracking()
                .Where(x => x.PessoaId == pessoaId.Value && x.Ativo)
                .Select(x => x.LojaId)
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            if (!lojaId.HasValue)
                return Forbid();

            consulta = consulta.Where(x => x.LojaId == lojaId.Value);
        }

        var sessao = await consulta.SingleOrDefaultAsync(HttpContext.RequestAborted);
        if (sessao is null)
            return NotFound();

        if (sessao.FechadoEm.HasValue)
            return RedirectToPage("/Caixa/Painel");

        Sessao = new SessaoFechamentoItem
        {
            Id = sessao.Id,
            Loja = sessao.Loja.Nome,
            PontoVenda = sessao.PontoVenda is null
                ? "PDV não identificado"
                : $"{sessao.PontoVenda.Codigo} - {sessao.PontoVenda.Nome}",
            Operador = sessao.Equipe?.Pessoa?.Nome ?? "Operador não identificado",
            AbertoEm = sessao.AbertoEm,
            SaldoInicial = sessao.ValorAbertura,
            SaldoEsperado = CalcularSaldo(sessao),
            QuantidadeMovimentacoes = sessao.Movimentacoes.Count
        };

        return null;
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

    public sealed class EntradaFechamento
    {
        [Range(typeof(decimal), "0", "9999999999999999",
            ErrorMessage = "Informe um valor contado válido.")]
        public decimal ValorContado { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999",
            ErrorMessage = "Informe um valor retirado válido.")]
        public decimal ValorRetirado { get; set; }

        [StringLength(250, ErrorMessage = "O motivo deve ter no máximo 250 caracteres.")]
        public string? MotivoFechamento { get; set; }

        [StringLength(250, ErrorMessage = "A justificativa da retirada deve ter no máximo 250 caracteres.")]
        public string? MotivoRetirada { get; set; }

        public int CaixaSessaoId { get; set; }
    }

    public sealed class SessaoFechamentoItem
    {
        public int Id { get; set; }
        public string Loja { get; set; } = string.Empty;
        public string PontoVenda { get; set; } = string.Empty;
        public string Operador { get; set; } = string.Empty;
        public DateTime AbertoEm { get; set; }
        public decimal SaldoInicial { get; set; }
        public decimal SaldoEsperado { get; set; }
        public int QuantidadeMovimentacoes { get; set; }
    }
}
