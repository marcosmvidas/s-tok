using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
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
    public bool PossuiPontosVenda { get; private set; }
    public string NomeLoja { get; private set; } = string.Empty;
    public DateTime? AbertoEm { get; private set; }
    public decimal? ValorAberturaAtual { get; private set; }
    public string? NomePontoVendaAtual { get; private set; }
    public decimal SaldoAnteriorEsperado { get; private set; }
    public bool PossuiSessaoAnterior { get; private set; }
    public List<SelectListItem> PontosVenda { get; private set; } = [];
    public List<SelectListItem> ResponsaveisEntrega { get; private set; } = [];

    public async Task OnGetAsync(int? pontoVendaId)
    {
        await CarregarDadosAsync(pontoVendaId);

        if (Entrada.PontoVendaId > 0)
        {
            Entrada.SaldoAnteriorConferido = SaldoAnteriorEsperado;
        }
    }

    public async Task<IActionResult> OnPostAbrirAsync()
    {
        if (!ModelState.IsValid)
        {
            await CarregarDadosAsync(Entrada.PontoVendaId);
            return Page();
        }

        var identityUserId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(identityUserId))
            return Challenge();

        var resultado = await _caixaService.AbrirCaixaAsync(
            Entrada.PontoVendaId,
            Entrada.SaldoAnteriorConferido,
            Entrada.ValorFundoEntregue,
            Entrada.ValorFundoConferido,
            Entrada.ResponsavelEntregaIdentityUserId,
            Entrada.MotivoDivergenciaAbertura,
            identityUserId,
            HttpContext.RequestAborted);

        if (!resultado.Sucesso)
        {
            ModelState.AddModelError(
                string.Empty,
                resultado.Erro ?? "Não foi possível abrir o caixa.");

            await CarregarDadosAsync(Entrada.PontoVendaId);
            return Page();
        }

        TempData["Sucesso"] = "Caixa aberto com sucesso. A conferência e a entrega do fundo foram registradas.";
        return RedirectToPage();
    }

    private async Task CarregarDadosAsync(int? pontoVendaId)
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
                x.LojaId,
                LojaNome = x.Loja != null ? x.Loja.Nome : null,
                LojaAtiva = x.Loja != null && x.Loja.Ativa
            })
            .SingleOrDefaultAsync(HttpContext.RequestAborted);

        if (equipe is null)
            return;

        PossuiVinculoEquipe = true;
        NomeLoja = equipe.LojaNome ?? "Não vinculada";
        LojaAtiva = equipe.LojaAtiva;

        if (!equipe.LojaId.HasValue || !LojaAtiva)
            return;

        var pontos = await _context.PontosVenda
            .AsNoTracking()
            .Where(x => x.LojaId == equipe.LojaId.Value && x.Ativo)
            .OrderBy(x => x.Codigo)
            .Select(x => new { x.Id, x.Codigo, x.Nome })
            .ToListAsync(HttpContext.RequestAborted);

        PontosVenda = pontos.Select(x => new SelectListItem
        {
            Value = x.Id.ToString(),
            Text = $"{x.Codigo} - {x.Nome}"
        }).ToList();

        PossuiPontosVenda = PontosVenda.Count > 0;

        var sessaoAberta = await _context.CaixaSessoes
            .AsNoTracking()
            .Where(x => x.EquipeId == equipe.Id && !x.FechadoEm.HasValue)
            .OrderByDescending(x => x.AbertoEm)
            .Select(x => new
            {
                x.AbertoEm,
                x.ValorAbertura,
                PontoVendaNome = x.PontoVenda != null
                    ? x.PontoVenda.Codigo + " - " + x.PontoVenda.Nome
                    : "PDV não identificado"
            })
            .FirstOrDefaultAsync(HttpContext.RequestAborted);

        if (sessaoAberta is not null)
        {
            PossuiSessaoAberta = true;
            AbertoEm = sessaoAberta.AbertoEm;
            ValorAberturaAtual = sessaoAberta.ValorAbertura;
            NomePontoVendaAtual = sessaoAberta.PontoVendaNome;
            return;
        }

        var pontoSelecionado = pontos.FirstOrDefault(x => x.Id == pontoVendaId)
            ?? pontos.FirstOrDefault();

        if (pontoSelecionado is null)
            return;

        Entrada.PontoVendaId = pontoSelecionado.Id;
        foreach (var opcao in PontosVenda)
            opcao.Selected = opcao.Value == pontoSelecionado.Id.ToString();

        var ultimaSessao = await _context.CaixaSessoes
            .AsNoTracking()
            .Where(x => x.PontoVendaId == pontoSelecionado.Id
                && x.FechadoEm.HasValue)
            .OrderByDescending(x => x.FechadoEm)
            .ThenByDescending(x => x.Id)
            .Select(x => new
            {
                x.ValorFechamento,
                x.SaldoEsperadoFechamento
            })
            .FirstOrDefaultAsync(HttpContext.RequestAborted);

        PossuiSessaoAnterior = ultimaSessao is not null;
        SaldoAnteriorEsperado = ultimaSessao is null
            ? 0m
            : ultimaSessao.ValorFechamento
                ?? ultimaSessao.SaldoEsperadoFechamento
                ?? 0m;

        var responsaveis = new Dictionary<string, IdentityUser>();
        foreach (var perfil in new[] { "SuperAdmin", "Admin" })
        {
            var usuariosDoPerfil = await _userManager.GetUsersInRoleAsync(perfil);
            foreach (var usuario in usuariosDoPerfil)
                responsaveis[usuario.Id] = usuario;
        }

        ResponsaveisEntrega = responsaveis.Values
            .OrderBy(x => x.UserName)
            .Select(x => new SelectListItem
            {
                Value = x.Id,
                Text = string.IsNullOrWhiteSpace(x.Email)
                    ? x.UserName ?? "Usuário de gestão"
                    : $"{x.UserName} ({x.Email})"
            })
            .ToList();
    }

    public sealed class EntradaAbertura
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecione um ponto de venda.")]
        public int PontoVendaId { get; set; }

        [Range(typeof(decimal), "0", "999999999999.99",
            ErrorMessage = "Informe um saldo anterior igual ou maior que zero.")]
        public decimal SaldoAnteriorConferido { get; set; }

        [Range(typeof(decimal), "0", "999999999999.99",
            ErrorMessage = "Informe um fundo entregue igual ou maior que zero.")]
        public decimal ValorFundoEntregue { get; set; }

        [Range(typeof(decimal), "0", "999999999999.99",
            ErrorMessage = "Informe o fundo contado igual ou maior que zero.")]
        public decimal ValorFundoConferido { get; set; }

        [Required(ErrorMessage = "Selecione quem entregou o fundo.")]
        public string ResponsavelEntregaIdentityUserId { get; set; } = string.Empty;

        [StringLength(250, ErrorMessage = "A justificativa deve ter no máximo 250 caracteres.")]
        public string? MotivoDivergenciaAbertura { get; set; }
    }
}
