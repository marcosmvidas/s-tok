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

    public async Task OnGetAsync(
        int paginaComAcesso = 1,
        int paginaSemAcesso = 1)
    {
        var equipesAtivas = _context.Equipe
            .AsNoTracking()
            .Where(e => e.Ativo);

        // Separa as consultas antes da paginação para não carregar toda a equipe.
        var consultaComAcesso = equipesAtivas
            .Where(e =>
                e.Pessoa.Usuario != null &&
                e.Pessoa.Usuario.IdentityUser != null)
            .Include(e => e.Pessoa)
                .ThenInclude(p => p.Usuario)
                    .ThenInclude(u => u!.IdentityUser)
            .Include(e => e.Loja)
            .OrderBy(e => e.Pessoa.Nome)
            .ThenBy(e => e.Id);

        var consultaSemAcesso = equipesAtivas
            .Where(e =>
                e.Pessoa.Usuario == null ||
                e.Pessoa.Usuario.IdentityUser == null)
            .Include(e => e.Pessoa)
            .Include(e => e.Loja)
            .OrderBy(e => e.Pessoa.Nome)
            .ThenBy(e => e.Id);

        var resultadoComAcesso = await PaginacaoHelper.PaginarAsync(
            consultaComAcesso,
            paginaComAcesso);

        var resultadoSemAcesso = await PaginacaoHelper.PaginarAsync(
            consultaSemAcesso,
            paginaSemAcesso);

        foreach (var equipe in resultadoComAcesso.Itens)
        {
            var identityUser = equipe.Pessoa.Usuario!.IdentityUser;
            var perfis = await _userManager.GetRolesAsync(identityUser);

            UsuariosComAcesso.Add(new UsuarioEquipeItem
            {
                PessoaId = equipe.PessoaId,
                IdentityUserId = identityUser.Id,
                NomeCompleto = equipe.Pessoa.Nome,
                Loja = equipe.Loja?.Nome ?? "Não vinculada",
                Email = identityUser.Email ?? string.Empty,
                Username = identityUser.UserName ?? string.Empty,
                Perfil = perfis.Count > 0
                    ? string.Join(", ", perfis)
                    : "Sem perfil",
                Situacao = "Acesso configurado"
            });
        }

        UsuariosSemAcesso = resultadoSemAcesso.Itens
            .Select(equipe => new UsuarioEquipeItem
            {
                PessoaId = equipe.PessoaId,
                NomeCompleto = equipe.Pessoa.Nome,
                Loja = equipe.Loja?.Nome ?? "Não vinculada",
                Perfil = "Sem acesso",
                Situacao = "Acesso pendente"
            })
            .ToList();

        MontarListagens(
            resultadoComAcesso.Paginacao,
            resultadoSemAcesso.Paginacao);
    }

    private void MontarListagens(
        PaginacaoModel paginacaoComAcesso,
        PaginacaoModel paginacaoSemAcesso)
    {
        // Cada grid mantém seu próprio parâmetro de página na URL.
        paginacaoComAcesso.ParametroPagina = "paginaComAcesso";
        paginacaoSemAcesso.ParametroPagina = "paginaSemAcesso";

        GridComAcesso = new GridListagemModel
        {
            Titulo = "Equipe com acesso",
            Descricao = "Membros que já possuem credenciais de acesso ao sistema.",
            MensagemVazia = "Os membros com acesso configurado aparecerão aqui.",
            ExibirCabecalho = false,
            PropriedadeId = nameof(UsuarioEquipeItem.IdentityUserId),
            PropriedadeNome = nameof(UsuarioEquipeItem.NomeCompleto),
            ParametroRota = "id",
            ContadorTexto = $"{paginacaoComAcesso.TotalRegistros} membro(s)",
            ContadorClasseCss = "ok",
            PaginaDetalhes = "/Equipe/Detalhes",
            PaginaAlterar = "/Equipe/Alterar",
            PaginaExcluir = "/Equipe/Excluir",
            TextoDetalhes = "Visualizar",
            TextoAlterar = "Editar",
            TextoExcluir = "Excluir",
            Paginacao = paginacaoComAcesso,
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
            ContadorTexto = $"{paginacaoSemAcesso.TotalRegistros} pendente(s)",
            ContadorClasseCss = "low",
            PaginaAcao = "/Equipe/Registro",
            TextoAcao = "Concluir cadastro",
            ClasseAcao = "btn btn-primary btn-sm",
            Paginacao = paginacaoSemAcesso,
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

    public sealed class UsuarioEquipeItem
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
