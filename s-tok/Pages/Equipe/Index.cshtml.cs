
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Pages.Shared;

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

    public GridListagemModel GridComAcesso { get; private set; } = new();
    public GridListagemModel GridSemAcesso { get; private set; } = new();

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
            .Where(u =>
                u.PessoaId.HasValue &&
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
                IdentityUserId = identityUser?.Id ?? string.Empty,
                NomeCompleto = equipe.Pessoa.Nome,
                Loja = equipe.Loja?.Nome ?? "Não vinculada",
                Email = identityUser?.Email ?? string.Empty,
                Username = identityUser?.UserName ?? string.Empty,
                Perfil = "Sem acesso",
                Situacao = "Acesso pendente"
            };

            if (identityUser is null)
            {
                UsuariosSemAcesso.Add(item);
                continue;
            }

            var perfis = await _userManager.GetRolesAsync(identityUser);

            item.Perfil = perfis.Count > 0
                ? string.Join(", ", perfis)
                : "Sem perfil";

            UsuariosComAcesso.Add(item);
        }

        MontarListagens();
    }

    private void MontarListagens()
    {
        GridComAcesso = new GridListagemModel
        {
            Titulo = "Equipe com acesso",
            Descricao = "Membros que já possuem credenciais de acesso ao sistema.",
            MensagemVazia = "Os membros com acesso configurado aparecerão aqui.",

            ExibirCabecalho = false,

            PropriedadeId = nameof(UsuarioEquipeItem.IdentityUserId),
            PropriedadeNome = nameof(UsuarioEquipeItem.NomeCompleto),
            ParametroRota = "id",

            ContadorTexto = $"{UsuariosComAcesso.Count} membro(s)",
            ContadorClasseCss = "ok",

            PaginaDetalhes = "/Equipe/Detalhes",
            PaginaAlterar = "/Equipe/Alterar",
            PaginaExcluir = "/Equipe/Excluir",

            TextoDetalhes = "Visualizar",
            TextoAlterar = "Editar",
            TextoExcluir = "Excluir",

            Colunas =
            [
                new GridColunaModel
                {
                    Titulo = "NOME",
                    Propriedade = nameof(UsuarioEquipeItem.NomeCompleto)
                },
                new GridColunaModel
                {
                    Titulo = "LOJA",
                    Propriedade = nameof(UsuarioEquipeItem.Loja)
                },
                new GridColunaModel
                {
                    Titulo = "E-MAIL",
                    Propriedade = nameof(UsuarioEquipeItem.Email)
                },
                new GridColunaModel
                {
                    Titulo = "USERNAME",
                    Propriedade = nameof(UsuarioEquipeItem.Username)
                },
                new GridColunaModel
                {
                    Titulo = "PERFIL",
                    Propriedade = nameof(UsuarioEquipeItem.Perfil)
                }
            ],

            Itens = UsuariosComAcesso.Cast<object>().ToList()
        };

        GridSemAcesso = new GridListagemModel
        {
            Titulo = "Equipe sem acesso",
            Descricao = "Membros cadastrados que ainda precisam concluir a configuração de acesso.",
            MensagemVazia = "Todos os membros possuem acesso configurado.",

            ExibirCabecalho = false,

            PropriedadeId = nameof(UsuarioEquipeItem.PessoaId),
            PropriedadeNome = nameof(UsuarioEquipeItem.NomeCompleto),
            ParametroRota = "pessoaId",

            ContadorTexto = $"{UsuariosSemAcesso.Count} pendente(s)",
            ContadorClasseCss = "low",

            PaginaAcao = "/Equipe/Registro",
            TextoAcao = "Concluir cadastro",
            ClasseAcao = "btn btn-primary btn-sm",

            Colunas =
            [
                new GridColunaModel
                {
                    Titulo = "NOME",
                    Propriedade = nameof(UsuarioEquipeItem.NomeCompleto)
                },
                new GridColunaModel
                {
                    Titulo = "LOJA",
                    Propriedade = nameof(UsuarioEquipeItem.Loja)
                },
                new GridColunaModel
                {
                    Titulo = "SITUAÇÃO",
                    Propriedade = nameof(UsuarioEquipeItem.Situacao),
                    Formato = "badge",
                    ClasseBadge = "low"
                }
            ],

            Itens = UsuariosSemAcesso.Cast<object>().ToList()
        };
    }

    public class UsuarioEquipeItem
    {
        public int PessoaId { get; set; }
        public string IdentityUserId { get; set; } = string.Empty;
        public string NomeCompleto { get; set; } = string.Empty;
        public string Loja { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Perfil { get; set; } = string.Empty;
        public string Situacao { get; set; } = string.Empty;
    }
}
