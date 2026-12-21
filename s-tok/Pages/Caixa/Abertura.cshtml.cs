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

[Authorize(Roles = "SuperAdmin,Admin")]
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
    public string? NomeOperadorAtual { get; private set; }
    public decimal SaldoAnteriorEsperado { get; private set; }
    public bool PossuiSessaoAnterior { get; private set; }
    public List<SelectListItem> PontosVenda { get; private set; } = [];
    public List<SelectListItem> Operadores { get; private set; } = [];
    public List<SelectListItem> ResponsaveisEntrega { get; private set; } = [];

    public async Task OnGetAsync(int? pontoVendaId)
    {
        await CarregarDadosAsync(pontoVendaId);

        if (Entrada.PontoVendaId > 0)
            Entrada.SaldoAnteriorConferido = SaldoAnteriorEsperado;
    }

    public async Task<IActionResult> OnPostAbrirAsync()
    {
        if (!ModelState.IsValid)
        {
            await CarregarDadosAsync(Entrada.PontoVendaId);
            return Page();
        }

        var usuarioAberturaIdentityUserId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(usuarioAberturaIdentityUserId))
            return Challenge();

        var resultado = await _caixaService.AbrirCaixaAsync(
            Entrada.PontoVendaId,
            Entrada.EquipeId,
            Entrada.SaldoAnteriorConferido,
            Entrada.ValorFundoEntregue,
            Entrada.ValorFundoConferido,
            Entrada.ResponsavelEntregaIdentityUserId,
            Entrada.MotivoDivergenciaAbertura,
            usuarioAberturaIdentityUserId,
            HttpContext.RequestAborted);

        if (!resultado.Sucesso)
        {
            ModelState.AddModelError(
                string.Empty,
                resultado.Erro ?? "Não foi possível abrir o caixa.");

            await CarregarDadosAsync(Entrada.PontoVendaId);
            return Page();
        }

        TempData["Sucesso"] =
            "Caixa aberto com sucesso. O operador, a abertura administrativa e a entrega do fundo foram registrados.";

        return RedirectToPage();
    }

    private async Task CarregarDadosAsync(int? pontoVendaId)
    {
        var usuarioAberturaIdentityUserId = _userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(usuarioAberturaIdentityUserId))
            return;

        int? lojaPermitidaId = null;

        if (User.IsInRole("SuperAdmin"))
        {
            PossuiVinculoEquipe = true;
            LojaAtiva = true;
            NomeLoja = "Lojas ativas";
        }
        else
        {
            var pessoaId = await _context.Usuarios
                .AsNoTracking()
                .Where(x => x.IdentityUserId == usuarioAberturaIdentityUserId)
                .Select(x => x.PessoaId)
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            if (!pessoaId.HasValue)
                return;

            var vinculoAdministrador = await _context.Equipe
                .AsNoTracking()
                .Where(x => x.PessoaId == pessoaId.Value && x.Ativo)
                .Select(x => new
                {
                    x.LojaId,
                    LojaAtiva = x.Loja != null && x.Loja.Ativa,
                    LojaNome = x.Loja != null ? x.Loja.Nome : null
                })
                .SingleOrDefaultAsync(HttpContext.RequestAborted);

            if (vinculoAdministrador is null)
                return;

            PossuiVinculoEquipe = true;
            LojaAtiva = vinculoAdministrador.LojaAtiva;
            NomeLoja = vinculoAdministrador.LojaNome ?? "Não vinculada";

            if (!vinculoAdministrador.LojaId.HasValue || !LojaAtiva)
                return;

            lojaPermitidaId = vinculoAdministrador.LojaId.Value;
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
                x.LojaId,
                x.Codigo,
                x.Nome,
                LojaNome = x.Loja.Nome
            })
            .ToListAsync(HttpContext.RequestAborted);

        PontosVenda = pontos.Select(x => new SelectListItem
        {
            Value = x.Id.ToString(),
            Text = $"{x.LojaNome} — {x.Codigo} - {x.Nome}"
        }).ToList();

        PossuiPontosVenda = PontosVenda.Count > 0;

        var pontoSelecionado = pontoVendaId.HasValue
            ? pontos.FirstOrDefault(x => x.Id == pontoVendaId.Value)
            : pontos.FirstOrDefault();

        if (pontoSelecionado is null)
        {
            await CarregarResponsaveisEntregaAsync(usuarioAberturaIdentityUserId);
            return;
        }

        Entrada.PontoVendaId = pontoSelecionado.Id;
        NomeLoja = pontoSelecionado.LojaNome;

        foreach (var opcao in PontosVenda)
            opcao.Selected = opcao.Value == pontoSelecionado.Id.ToString();

        var sessaoAberta = await _context.CaixaSessoes
            .AsNoTracking()
            .Where(x => x.PontoVendaId == pontoSelecionado.Id && !x.FechadoEm.HasValue)
            .Select(x => new
            {
                x.AbertoEm,
                x.ValorAbertura,
                NomeOperador = x.Equipe!.Pessoa.Nome,
                PontoVendaNome = x.PontoVenda!.Codigo + " - " + x.PontoVenda.Nome
            })
            .FirstOrDefaultAsync(HttpContext.RequestAborted);

        if (sessaoAberta is not null)
        {
            PossuiSessaoAberta = true;
            AbertoEm = sessaoAberta.AbertoEm;
            ValorAberturaAtual = sessaoAberta.ValorAbertura;
            NomePontoVendaAtual = sessaoAberta.PontoVendaNome;
            NomeOperadorAtual = sessaoAberta.NomeOperador;
            await CarregarResponsaveisEntregaAsync(usuarioAberturaIdentityUserId);
            return;
        }

        var ultimaSessao = await _context.CaixaSessoes
            .AsNoTracking()
            .Where(x => x.PontoVendaId == pontoSelecionado.Id && x.FechadoEm.HasValue)
            .OrderByDescending(x => x.FechadoEm)
            .ThenByDescending(x => x.Id)
            .Select(x => new
            {
                x.ValorFechamento,
                x.SaldoRemanescenteGaveta,
                x.SaldoEsperadoFechamento
            })
            .FirstOrDefaultAsync(HttpContext.RequestAborted);

        PossuiSessaoAnterior = ultimaSessao is not null;
        SaldoAnteriorEsperado = ultimaSessao is null
            ? 0m
            : ultimaSessao.SaldoRemanescenteGaveta
                ?? ultimaSessao.ValorFechamento
                ?? ultimaSessao.SaldoEsperadoFechamento
                ?? 0m;

        var equipeOcupadaIds = await _context.CaixaSessoes
            .AsNoTracking()
            .Where(x => !x.FechadoEm.HasValue)
            .Select(x => x.EquipeId)
            .ToListAsync(HttpContext.RequestAborted);

        var equipesDaLoja = await _context.Equipe
            .AsNoTracking()
            .Where(x => x.Ativo
                && x.LojaId == pontoSelecionado.LojaId
                && x.Pessoa.Usuario != null)
            .OrderBy(x => x.Pessoa.Nome)
            .Select(x => new
            {
                x.Id,
                Nome = x.Pessoa.Nome,
                IdentityUserId = x.Pessoa.Usuario!.IdentityUserId
            })
            .ToListAsync(HttpContext.RequestAborted);

        foreach (var equipe in equipesDaLoja)
        {
            if (equipeOcupadaIds.Contains(equipe.Id))
                continue;

            var operador = await _userManager.FindByIdAsync(equipe.IdentityUserId);
            if (operador is null
                || !await _userManager.IsInRoleAsync(operador, "Operador"))
                continue;

            Operadores.Add(new SelectListItem
            {
                Value = equipe.Id.ToString(),
                Text = $"{equipe.Nome} ({operador.UserName})",
                Selected = Entrada.EquipeId == equipe.Id
            });
        }

        await CarregarResponsaveisEntregaAsync(usuarioAberturaIdentityUserId);
    }

    private async Task CarregarResponsaveisEntregaAsync(string usuarioAtualId)
    {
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
                    : $"{x.UserName} ({x.Email})",
                Selected = string.IsNullOrWhiteSpace(Entrada.ResponsavelEntregaIdentityUserId)
                    ? x.Id == usuarioAtualId
                    : x.Id == Entrada.ResponsavelEntregaIdentityUserId
            })
            .ToList();

        if (string.IsNullOrWhiteSpace(Entrada.ResponsavelEntregaIdentityUserId))
            Entrada.ResponsavelEntregaIdentityUserId = usuarioAtualId;
    }

    public sealed class EntradaAbertura
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecione um ponto de venda.")]
        public int PontoVendaId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Selecione o operador que assumirá o caixa.")]
        public int EquipeId { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999",
            ErrorMessage = "Informe um saldo anterior igual ou maior que zero.")]
        public decimal SaldoAnteriorConferido { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999",
            ErrorMessage = "Informe um fundo entregue igual ou maior que zero.")]
        public decimal ValorFundoEntregue { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999",
            ErrorMessage = "Informe o fundo contado igual ou maior que zero.")]
        public decimal ValorFundoConferido { get; set; }

        [Required(ErrorMessage = "Selecione quem entregou o fundo.")]
        public string ResponsavelEntregaIdentityUserId { get; set; } = string.Empty;

        [StringLength(250, ErrorMessage = "A justificativa deve ter no máximo 250 caracteres.")]
        public string? MotivoDivergenciaAbertura { get; set; }
    }
}
