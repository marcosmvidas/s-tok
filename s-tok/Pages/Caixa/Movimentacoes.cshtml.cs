using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Models.Enums;
using s_tok.Services;

namespace s_tok.Pages.Caixa;

public class MovimentacoesModel : PageModel
{
    private readonly S_tokDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly CaixaService _caixaService;

    public MovimentacoesModel(
        S_tokDbContext context,
        UserManager<IdentityUser> userManager,
        CaixaService caixaService)
    {
        _context = context;
        _userManager = userManager;
        _caixaService = caixaService;
    }

    [BindProperty]
    public EntradaMovimentacao Entrada { get; set; } = new();

    public List<SessaoCaixaItem> SessoesAbertas { get; private set; } = [];
    public List<MovimentacaoItem> Movimentacoes { get; private set; } = [];
    public bool PossuiVinculoEquipe { get; private set; }
    public bool PossuiSessaoAberta => SessoesAbertas.Count > 0;

    public async Task OnGetAsync()
    {
        await CarregarDadosAsync();
    }

    public async Task<IActionResult> OnPostRegistrarAsync()
    {
        if (!ModelState.IsValid)
        {
            await CarregarDadosAsync();
            return Page();
        }

        var identityUserId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(identityUserId))
            return Challenge();

        var resultado = await _caixaService.RegistrarMovimentacaoAsync(
            Entrada.CaixaSessaoId,
            Entrada.Tipo,
            Entrada.Valor,
            Entrada.Motivo,
            identityUserId,
            HttpContext.RequestAborted);

        if (!resultado.Sucesso)
        {
            ModelState.AddModelError(string.Empty,
                resultado.Erro ?? "Não foi possível registrar a movimentação.");
            await CarregarDadosAsync();
            return Page();
        }

        TempData["Sucesso"] = "Movimentação registrada com sucesso.";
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

        var equipeId = await _context.Equipe
            .AsNoTracking()
            .Where(x => x.PessoaId == pessoaId.Value && x.Ativo)
            .Select(x => (int?)x.Id)
            .SingleOrDefaultAsync(HttpContext.RequestAborted);

        if (!equipeId.HasValue)
            return;

        PossuiVinculoEquipe = true;

        var sessoes = await _context.CaixaSessoes
            .AsNoTracking()
            .Include(x => x.Loja)
            .Where(x => x.EquipeId == equipeId.Value)
            .OrderByDescending(x => x.AbertoEm)
            .ToListAsync(HttpContext.RequestAborted);

        SessoesAbertas = sessoes
            .Where(x => !x.FechadoEm.HasValue)
            .Select(x => new SessaoCaixaItem
            {
                Id = x.Id,
                Loja = x.Loja.Nome,
                AbertoEm = x.AbertoEm,
                ValorAbertura = x.ValorAbertura
            })
            .ToList();

        if (Entrada.CaixaSessaoId == 0 && SessoesAbertas.Count > 0)
            Entrada.CaixaSessaoId = SessoesAbertas[0].Id;

        var idsSessoes = sessoes.Select(x => x.Id).ToList();

        if (idsSessoes.Count == 0)
            return;

        var cultura = CultureInfo.GetCultureInfo("pt-BR");

        Movimentacoes = await _context.MovimentacoesCaixa
            .AsNoTracking()
            .Where(x => idsSessoes.Contains(x.CaixaSessaoId))
            .OrderByDescending(x => x.DataHora)
            .Take(100)
            .Select(x => new MovimentacaoItem
            {
                Id = x.Id,
                DataHora = x.DataHora,
                Tipo = x.Tipo,
                Valor = x.Valor,
                Motivo = x.Motivo,
                Responsavel = x.Responsavel.UserName ?? x.Responsavel.Email ?? "Usuário",
                Loja = x.CaixaSessao.Loja.Nome
            })
            .ToListAsync(HttpContext.RequestAborted);
    }

    public static string NomeTipo(TipoMovimentacaoCaixa tipo) => tipo switch
    {
        TipoMovimentacaoCaixa.Suprimento => "Suprimento",
        TipoMovimentacaoCaixa.Sangria => "Sangria",
        TipoMovimentacaoCaixa.Venda => "Venda em dinheiro",
        TipoMovimentacaoCaixa.Devolucao => "Devolução em dinheiro",
        TipoMovimentacaoCaixa.AjusteEntrada => "Ajuste de entrada",
        TipoMovimentacaoCaixa.AjusteSaida => "Ajuste de saída",
        _ => "Não identificado"
    };

    public static string ClasseTipo(TipoMovimentacaoCaixa tipo) => tipo switch
    {
        TipoMovimentacaoCaixa.Suprimento or TipoMovimentacaoCaixa.Venda
            or TipoMovimentacaoCaixa.AjusteEntrada => "text-success",
        TipoMovimentacaoCaixa.Sangria or TipoMovimentacaoCaixa.Devolucao
            or TipoMovimentacaoCaixa.AjusteSaida => "text-danger",
        _ => "text-body"
    };

    public sealed class EntradaMovimentacao
    {
        [Range(1, int.MaxValue, ErrorMessage = "Selecione uma sessão de caixa válida.")]
        public int CaixaSessaoId { get; set; }

        [EnumDataType(typeof(TipoMovimentacaoCaixa))]
        public TipoMovimentacaoCaixa Tipo { get; set; }

        [Range(typeof(decimal), "0.01", "999999999999.99",
            ErrorMessage = "Informe um valor maior que zero.")]
        public decimal Valor { get; set; }

        [Required(ErrorMessage = "Informe o motivo da movimentação.")]
        [StringLength(250, ErrorMessage = "O motivo deve ter no máximo 250 caracteres.")]
        public string Motivo { get; set; } = string.Empty;
    }

    public sealed class SessaoCaixaItem
    {
        public int Id { get; set; }
        public string Loja { get; set; } = string.Empty;
        public DateTime AbertoEm { get; set; }
        public decimal ValorAbertura { get; set; }
    }

    public sealed class MovimentacaoItem
    {
        public int Id { get; set; }
        public DateTime DataHora { get; set; }
        public TipoMovimentacaoCaixa Tipo { get; set; }
        public decimal Valor { get; set; }
        public string Motivo { get; set; } = string.Empty;
        public string Responsavel { get; set; } = string.Empty;
        public string Loja { get; set; } = string.Empty;
    }
}
