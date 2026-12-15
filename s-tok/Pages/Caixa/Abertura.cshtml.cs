using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Services;

namespace s_tok.Pages.Caixa;

[Authorize]
public class AberturaModel : PageModel
{
    private readonly S_tokDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly CaixaService _caixaService;

    public AberturaModel(
        S_tokDbContext context,
        UserManager<IdentityUser> userManager,
        CaixaService caixaService)
    {
        _context = context;
        _userManager = userManager;
        _caixaService = caixaService;
    }

    [BindProperty]
    public EntradaAbertura Entrada { get; set; } = new();

    public bool PossuiVinculoEquipe { get; private set; }
    public bool LojaAtiva { get; private set; }
    public bool PossuiSessaoAberta { get; private set; }
    public string NomeLoja { get; private set; } = string.Empty;
    public DateTime? AbertoEm { get; private set; }
    public decimal? ValorAberturaAtual { get; private set; }

    public async Task OnGetAsync()
    {
        await CarregarDadosAsync();
    }

    public async Task<IActionResult> OnPostAbrirAsync()
    {
        if (!ModelState.IsValid)
        {
            await CarregarDadosAsync();
            return Page();
        }

        var identityUserId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Challenge();

        var resultado = await _caixaService.AbrirCaixaAsync(
            Entrada.ValorAbertura,
            identityUserId,
            HttpContext.RequestAborted);

        if (!resultado.Sucesso)
        {
            ModelState.AddModelError(
                string.Empty,
                resultado.Erro ?? "Não foi possível abrir o caixa.");

            await CarregarDadosAsync();
            return Page();
        }

        TempData["Sucesso"] = "Caixa aberto com sucesso.";
        return RedirectToPage();
    }

    private async Task CarregarDadosAsync()
    {
        var identityUserId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(identityUserId))
            return;

        var pessoaId = await _context.Usuarios
            .AsNoTracking()
            .Where(x => x.IdentityUserId == identityUserId)
            .Select(x => x.PessoaId)
            .SingleOrDefaultAsync(HttpContext.RequestAborted);

        if (!pessoaId.HasValue)
            return;

        var equipe = await _context.Equipe
            .AsNoTracking()
            .Where(x => x.PessoaId == pessoaId.Value && x.Ativo)
            .Select(x => new
            {
                x.Id,
                LojaNome = x.Loja != null ? x.Loja.Nome : null,
                LojaAtiva = x.Loja != null && x.Loja.Ativa
            })
            .SingleOrDefaultAsync(HttpContext.RequestAborted);

        if (equipe is null)
            return;

        PossuiVinculoEquipe = true;
        NomeLoja = equipe.LojaNome ?? "Não vinculada";
        LojaAtiva = equipe.LojaAtiva;

        var sessaoAberta = await _context.CaixaSessoes
            .AsNoTracking()
            .Where(x => x.EquipeId == equipe.Id && !x.FechadoEm.HasValue)
            .OrderByDescending(x => x.AbertoEm)
            .Select(x => new
            {
                x.AbertoEm,
                x.ValorAbertura
            })
            .FirstOrDefaultAsync(HttpContext.RequestAborted);

        if (sessaoAberta is null)
            return;

        PossuiSessaoAberta = true;
        AbertoEm = sessaoAberta.AbertoEm;
        ValorAberturaAtual = sessaoAberta.ValorAbertura;
    }

    public sealed class EntradaAbertura
    {
        [Range(typeof(decimal), "0", "999999999999.99",
            ErrorMessage = "Informe um valor igual ou maior que zero.")]
        public decimal ValorAbertura { get; set; }
    }
}
