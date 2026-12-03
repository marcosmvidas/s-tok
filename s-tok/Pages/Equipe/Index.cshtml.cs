
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Equipe;

[Authorize(Roles = "SuperAdmin,Admin")]
public class IndexModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly S_tokDbContext _context;

    public IndexModel(
        UserManager<IdentityUser> userManager,
        S_tokDbContext context)
    {
        _userManager = userManager;
        _context = context;
    }

    public List<UsuarioEquipeItem> UsuariosComAcesso { get; private set; } = [];
    public List<UsuarioEquipeItem> UsuariosSemAcesso { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var equipes = await _context.Equipe
            .AsNoTracking()
            .Where(e => e.Ativo)
            .Include(e => e.Pessoa)
            .Include(e => e.Loja)
            .OrderBy(e => e.Pessoa.Nome)
            .ToListAsync();

        var pessoaIds = equipes
            .Select(e => e.PessoaId)
            .ToList();

        var cadastros = await _context.Usuarios
            .AsNoTracking()
            .Where(u => u.PessoaId.HasValue &&
                        pessoaIds.Contains(u.PessoaId.Value))
            .ToListAsync();

        var cadastrosPorPessoa = cadastros
            .Where(u => u.PessoaId.HasValue)
            .ToDictionary(u => u.PessoaId!.Value);

        var identityIds = cadastros
            .Select(u => u.IdentityUserId)
            .Distinct()
            .ToList();

        var usuariosIdentity = await _userManager.Users
            .Where(u => identityIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id);

        foreach (var equipe in equipes)
        {
            cadastrosPorPessoa.TryGetValue(
                equipe.PessoaId,
                out var cadastro);

            IdentityUser? identityUser = null;

            if (cadastro is not null)
            {
                usuariosIdentity.TryGetValue(
                    cadastro.IdentityUserId,
                    out identityUser);
            }

            var item = new UsuarioEquipeItem
            {
                PessoaId = equipe.PessoaId,
                NomeCompleto = equipe.Pessoa.Nome,
                Loja = equipe.Loja?.Nome ?? "Não vinculada",
                Email = identityUser?.Email ?? string.Empty,
                EmailConfirmado = identityUser?.EmailConfirmed ?? false,
                Perfil = "Sem acesso"
            };

            if (identityUser is null)
            {
                UsuariosSemAcesso.Add(item);
                continue;
            }

            var perfis = await _userManager.GetRolesAsync(identityUser);

            item.Email = identityUser.Email ?? string.Empty;
            item.Perfil = perfis.Count > 0
                ? string.Join(", ", perfis)
                : "Sem perfil";

            UsuariosComAcesso.Add(item);
        }
    }

    public class UsuarioEquipeItem
    {
        public int PessoaId { get; set; }
        public string NomeCompleto { get; set; } = string.Empty;
        public string Loja { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Perfil { get; set; } = string.Empty;
        public bool EmailConfirmado { get; set; }
    }
}
