using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Services.Autorizacao;

namespace s_tok.Pages.Configuracoes.Permissoes;

[Authorize(Roles = "SuperAdmin")]
public class IndexModel : PageModel
{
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

    public async Task OnGetAsync()
    {
        await CarregarMembrosAsync();
    }

    public async Task<IActionResult> OnPostSalvarAsync(
        string identityUserId,
        List<string> permissoes)
    {
        if (string.IsNullOrWhiteSpace(identityUserId))
            return BadRequest();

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
            await CarregarMembrosAsync();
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
            var resultado = permissoesSelecionadas.Contains(permissao)
                ? await _permissaoService.ConcederAsync(identityUserId, permissao)
                : await _permissaoService.RevogarAsync(identityUserId, permissao);

            if (!resultado.Succeeded)
            {
                await transacao.RollbackAsync();

                foreach (var erro in resultado.Errors)
                    ModelState.AddModelError(string.Empty, erro.Description);

                await CarregarMembrosAsync();
                return Page();
            }
        }

        if (!atuais.SetEquals(permissoesSelecionadas))
            await _userManager.UpdateSecurityStampAsync(usuario);

        await transacao.CommitAsync();

        TempData["Sucesso"] =
            "Permissões atualizadas. O membro deverá entrar novamente no sistema para renovar suas permissões.";
        return RedirectToPage();
    }

    private async Task CarregarMembrosAsync()
    {
        var cadastros = await _context.Usuarios
            .AsNoTracking()
            .Where(u => u.PessoaId.HasValue &&
                _context.Equipe.Any(e => e.PessoaId == u.PessoaId.Value && e.Ativo))
            .OrderBy(u => u.NomeCompleto)
            .Select(u => new { u.IdentityUserId, u.NomeCompleto })
            .ToListAsync();

        foreach (var cadastro in cadastros)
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

            Membros.Add(new MembroPermissoesItem
            {
                IdentityUserId = usuario.Id,
                NomeCompleto = cadastro.NomeCompleto,
                Email = usuario.Email ?? string.Empty,
                Perfil = perfis.Count == 0 ? "Sem perfil" : string.Join(", ", perfis),
                Permissoes = PermissoesSistema.Todas
                    .Select(p => new PermissaoItem
                    {
                        Codigo = p,
                        Descricao = Descrever(p),
                        Concedida = concedidas.Contains(p)
                    })
                    .ToList()
            });
        }
    }

    private static string Descrever(string permissao) => permissao switch
    {
        PermissoesSistema.VendasCancelar => "Solicitar cancelamento de venda",
        PermissoesSistema.VendasAprovarCancelamento => "Aprovar cancelamento de venda",
        PermissoesSistema.VendasDevolver => "Autorizar devolução",
        PermissoesSistema.CaixaRealizarSangria => "Realizar sangria",
        PermissoesSistema.CaixaAprovarSangria => "Aprovar sangria",
        PermissoesSistema.EstoqueAjustar => "Ajustar estoque",
        _ => permissao
    };

    public sealed class MembroPermissoesItem
    {
        public string IdentityUserId { get; set; } = string.Empty;
        public string NomeCompleto { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Perfil { get; set; } = string.Empty;
        public List<PermissaoItem> Permissoes { get; set; } = [];
    }

    public sealed class PermissaoItem
    {
        public string Codigo { get; set; } = string.Empty;
        public string Descricao { get; set; } = string.Empty;
        public bool Concedida { get; set; }
    }
}
