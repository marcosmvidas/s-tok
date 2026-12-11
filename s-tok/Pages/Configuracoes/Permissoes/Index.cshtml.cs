using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Pages.Shared;
using s_tok.Services.Autorizacao;

namespace s_tok.Pages.Configuracoes.Permissoes;

[Authorize(Roles = "SuperAdmin")]
public class IndexModel : PageModel
{
    private const int TamanhoPagina = 10;

    private readonly UserManager<IdentityUser> _userManager;
    private readonly S_tokDbContext _context;
    private readonly IPermissaoService _permissaoService;

    public IndexModel(
        UserManager<IdentityUser> userManager,
        S_tokDbContext context,
        IPermissaoService permissaoService)
    {
        _userManager = userManager;
        _context = context;
        _permissaoService = permissaoService;
    }

    public List<MembroPermissoesItem> Membros { get; private set; } = [];
    public PaginacaoModel Paginacao { get; private set; } = new();
    public GridListagemModel Grid { get; private set; } = new();
    public string Busca { get; private set; } = string.Empty;

    public async Task OnGetAsync(int pagina = 1, string? busca = null)
    {
        await CarregarPaginaAsync(pagina, busca);
    }

    public async Task<IActionResult> OnPostSalvarAsync(
        string identityUserId,
        List<string>? permissoes,
        int pagina = 1,
        string? busca = null)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            return BadRequest();

        var membroAtivo = await _context.Usuarios.AnyAsync(u =>
            u.IdentityUserId == identityUserId &&
            u.PessoaId.HasValue &&
            _context.Equipe.Any(e =>
                e.PessoaId == u.PessoaId.Value &&
                e.Ativo));

        if (!membroAtivo)
            return NotFound();

        var usuario = await _userManager.FindByIdAsync(identityUserId);
        if (usuario is null)
            return NotFound();

        var perfis = await _userManager.GetRolesAsync(usuario);
        if (perfis.Contains("SuperAdmin"))
            return Forbid();

        var permissoesSelecionadas = (permissoes ?? [])
            .Distinct(StringComparer.Ordinal)
            .ToHashSet(StringComparer.Ordinal);

        if (permissoesSelecionadas.Any(p => !PermissoesSistema.Todas.Contains(p)))
        {
            ModelState.AddModelError(string.Empty,
                "A solicitação contém uma permissão desconhecida.");

            await CarregarPaginaAsync(pagina, busca);
            ViewData["ModalAbrirId"] = $"modalPermissoes-{identityUserId}";
            return Page();
        }

        var claimsAtuais = await _userManager.GetClaimsAsync(usuario);
        var atuais = claimsAtuais
            .Where(c => c.Type == PermissoesSistema.TipoClaim)
            .Select(c => c.Value)
            .ToHashSet(StringComparer.Ordinal);

        await using var transacao = await _context.Database.BeginTransactionAsync();

        foreach (var permissao in PermissoesSistema.Todas)
        {
            var concedida = permissoesSelecionadas.Contains(permissao);
            var jaConcedida = atuais.Contains(permissao);

            if (concedida == jaConcedida)
                continue;

            var resultado = concedida
                ? await _permissaoService.ConcederAsync(identityUserId, permissao)
                : await _permissaoService.RevogarAsync(identityUserId, permissao);

            if (!resultado.Succeeded)
            {
                await transacao.RollbackAsync();

                foreach (var erro in resultado.Errors)
                    ModelState.AddModelError(string.Empty, erro.Description);

                await CarregarPaginaAsync(pagina, busca);
                ViewData["ModalAbrirId"] = $"modalPermissoes-{identityUserId}";
                return Page();
            }
        }

        if (!atuais.SetEquals(permissoesSelecionadas))
        {
            var resultadoStamp = await _userManager.UpdateSecurityStampAsync(usuario);

            if (!resultadoStamp.Succeeded)
            {
                await transacao.RollbackAsync();

                foreach (var erro in resultadoStamp.Errors)
                    ModelState.AddModelError(string.Empty, erro.Description);

                await CarregarPaginaAsync(pagina, busca);
                ViewData["ModalAbrirId"] = $"modalPermissoes-{identityUserId}";
                return Page();
            }
        }

        await transacao.CommitAsync();

        TempData["Sucesso"] =
            "Permissões atualizadas. O membro deverá entrar novamente no sistema para renovar suas permissões.";

        return RedirectToPage(new { pagina, busca });
    }

    private async Task CarregarPaginaAsync(int pagina, string? busca)
    {
        Busca = busca?.Trim() ?? string.Empty;

        var consulta = _context.Usuarios
            .AsNoTracking()
            .Where(u =>
                u.PessoaId.HasValue &&
                _context.Equipe.Any(e =>
                    e.PessoaId == u.PessoaId.Value &&
                    e.Ativo));

        if (!string.IsNullOrWhiteSpace(Busca))
        {
            var termo = Busca.ToLowerInvariant();

            consulta = consulta.Where(u =>
                u.NomeCompleto.ToLower().Contains(termo) ||
                (u.IdentityUser.Email != null &&
                    u.IdentityUser.Email.ToLower().Contains(termo)) ||
                (u.IdentityUser.UserName != null &&
                    u.IdentityUser.UserName.ToLower().Contains(termo)));
        }

        var consultaListagem = consulta
            .OrderBy(u => u.NomeCompleto)
            .ThenBy(u => u.Id)
            .Select(u => new MembroConsultaItem
            {
                IdentityUserId = u.IdentityUserId,
                NomeCompleto = u.NomeCompleto,
                Email = u.IdentityUser.Email ?? string.Empty,
                Username = u.IdentityUser.UserName ?? string.Empty
            });

        var resultado = await PaginacaoHelper.PaginarAsync(
            consultaListagem,
            pagina,
            TamanhoPagina);

        Paginacao = resultado.Paginacao;
        Paginacao.ParametroPagina = "pagina";

        foreach (var cadastro in resultado.Itens)
        {
            var usuario = await _userManager.FindByIdAsync(cadastro.IdentityUserId);
            if (usuario is null)
                continue;

            var perfis = await _userManager.GetRolesAsync(usuario);
            if (perfis.Contains("SuperAdmin"))
                continue;

            var claims = await _userManager.GetClaimsAsync(usuario);
            var concedidas = claims
                .Where(c => c.Type == PermissoesSistema.TipoClaim)
                .Select(c => c.Value)
                .ToHashSet(StringComparer.Ordinal);

            var permissoes = PermissoesSistema.Catalogo
                .Select(p => new PermissaoItem
                {
                    Codigo = p.Codigo,
                    Modulo = p.Modulo,
                    Descricao = p.Descricao,
                    Concedida = concedidas.Contains(p.Codigo)
                })
                .ToList();

            Membros.Add(new MembroPermissoesItem
            {
                IdentityUserId = usuario.Id,
                NomeCompleto = cadastro.NomeCompleto,
                Email = cadastro.Email,
                Username = cadastro.Username,
                Perfil = perfis.Count == 0 ? "Sem perfil" : string.Join(", ", perfis),
                TotalPermissoesConcedidas = permissoes.Count(p => p.Concedida),
                TotalPermissoes = permissoes.Count,
                Permissoes = permissoes
            });
        }

        Grid = new GridListagemModel
        {
            Titulo = "Membros da equipe",
            Descricao = "Gerencie individualmente as permissões de acesso aos módulos do sistema.",
            MensagemVazia = string.IsNullOrWhiteSpace(Busca)
                ? "Nenhum membro ativo com acesso ao sistema foi encontrado."
                : "Nenhum membro corresponde ao termo pesquisado.",
            ExibirCabecalho = false,
            PropriedadeId = nameof(MembroPermissoesItem.IdentityUserId),
            PropriedadeNome = nameof(MembroPermissoesItem.NomeCompleto),
            AcaoModalId = "modalPermissoes",
            TextoAcaoModal = "Permissões",
            ClasseAcaoModal = "btn btn-sm btn-outline-primary",
            Paginacao = Paginacao,
            ContadorTexto = $"{Paginacao.TotalRegistros} membro(s)",
            Colunas =
            [
                new GridColunaModel
                {
                    Titulo = "MEMBRO",
                    Propriedade = nameof(MembroPermissoesItem.NomeCompleto),
                    ClasseCss = "product-name"
                },
                new GridColunaModel
                {
                    Titulo = "E-MAIL",
                    Propriedade = nameof(MembroPermissoesItem.Email)
                },
                new GridColunaModel
                {
                    Titulo = "PERFIL",
                    Propriedade = nameof(MembroPermissoesItem.Perfil)
                },
                new GridColunaModel
                {
                    Titulo = "PERMISSÕES",
                    Propriedade = nameof(MembroPermissoesItem.ResumoPermissoes)
                }
            ],
            Itens = Membros.Cast<object>().ToList()
        };
    }

    private sealed class MembroConsultaItem
    {
        public string IdentityUserId { get; set; } = string.Empty;
        public string NomeCompleto { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
    }

    public sealed class MembroPermissoesItem
    {
        public string IdentityUserId { get; set; } = string.Empty;
        public string NomeCompleto { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Perfil { get; set; } = string.Empty;
        public int TotalPermissoesConcedidas { get; set; }
        public int TotalPermissoes { get; set; }
        public string ResumoPermissoes =>
            $"{TotalPermissoesConcedidas} de {TotalPermissoes} concedida(s)";
        public List<PermissaoItem> Permissoes { get; set; } = [];
    }

    public sealed class PermissaoItem
    {
        public string Codigo { get; set; } = string.Empty;
        public string Modulo { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public bool Concedida { get; set; }
    }
}
