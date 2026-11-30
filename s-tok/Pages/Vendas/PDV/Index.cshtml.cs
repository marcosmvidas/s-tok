using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Vendas.PDV;

public class IndexModel : PageModel
{
    private readonly S_tokDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public IndexModel(
        S_tokDbContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public string OperadorNome { get; private set; } = "Operador";
    public string LojaNome { get; private set; } = "Loja não identificada";
    public string MensagemOperacional { get; private set; } = string.Empty;

    public bool ContextoValido { get; private set; }
    public bool CaixaAberto { get; private set; }
    public int? CaixaSessaoId { get; private set; }

    public async Task OnGetAsync()
    {
        var contexto = await ObterContextoAsync();

        if (contexto.Usuario is null ||
            contexto.Equipe is null ||
            contexto.Loja is null ||
            !contexto.Equipe.Ativo ||
            !contexto.Loja.Ativa)
        {
            MensagemOperacional =
                "Seu usuário não possui uma equipe ativa vinculada a uma loja ativa. " +
                "Solicite ao administrador a verificação do cadastro.";

            return;
        }

        ContextoValido = true;
        OperadorNome = contexto.Usuario.NomeCompleto;
        LojaNome = contexto.Loja.Nome;

        var sessao = await _context.CaixaSessoes
            .AsNoTracking()
            .Where(c =>
                c.LojaId == contexto.Loja.Id &&
                c.EquipeId == contexto.Equipe.Id &&
                c.FechadoEm == null)
            .OrderByDescending(c => c.AbertoEm)
            .FirstOrDefaultAsync();

        if (sessao is null)
        {
            MensagemOperacional =
                "Não existe um caixa aberto para seu usuário nesta loja.";

            return;
        }

        CaixaAberto = true;
        CaixaSessaoId = sessao.Id;
    }

    public async Task<IActionResult> OnGetBuscarAsync(
        [FromQuery] string? termo)
    {
        var contexto = await ObterContextoAsync();

        if (contexto.Equipe is null ||
            contexto.Loja is null ||
            !contexto.Equipe.Ativo ||
            !contexto.Loja.Ativa)
        {
            return new JsonResult(new
            {
                sucesso = false,
                mensagem = "Usuário ou loja sem permissão para operar."
            })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }

        var caixaAberto = await _context.CaixaSessoes
            .AsNoTracking()
            .AnyAsync(c =>
                c.LojaId == contexto.Loja.Id &&
                c.EquipeId == contexto.Equipe.Id &&
                c.FechadoEm == null);

        if (!caixaAberto)
        {
            return new JsonResult(new
            {
                sucesso = false,
                mensagem = "Abra o caixa antes de pesquisar produtos."
            })
            {
                StatusCode = StatusCodes.Status409Conflict
            };
        }

        termo = termo?.Trim();

        if (string.IsNullOrWhiteSpace(termo) || termo.Length < 2)
        {
            return new JsonResult(new
            {
                sucesso = false,
                mensagem = "Informe pelo menos dois caracteres para pesquisar."
            });
        }

        var produtos = await _context.Produtos
            .AsNoTracking()
            .Where(p =>
                p.Ativo &&
                (
                    p.Codigo.Contains(termo) ||
                    p.Nome.Contains(termo) ||
                    p.Itens.Any(i =>
                        i.Ativo &&
                        i.CodigoBarras != null &&
                        i.CodigoBarras.Contains(termo))
                ))
            .Include(p => p.Itens.Where(i => i.Ativo))
            .OrderBy(p => p.Nome)
            .Take(20)
            .ToListAsync();

        if (produtos.Count == 0)
        {
            return new JsonResult(new
            {
                sucesso = true,
                mensagem = "Nenhum produto encontrado.",
                produtos = Array.Empty<object>()
            });
        }

        var produtoIds = produtos.Select(p => p.Id).ToList();

        var saldos = await _context.Estoques
            .AsNoTracking()
            .Where(e =>
                e.LojaId == contexto.Loja.Id &&
                produtoIds.Contains(e.ProdutoId))
            .Select(e => new
            {
                e.ProdutoId,
                e.Quantidade
            })
            .ToListAsync();

        var estoquePorProduto = saldos.ToDictionary(
            x => x.ProdutoId,
            x => x.Quantidade);

        var resultados = produtos.SelectMany(produto =>
        {
            var estoque = estoquePorProduto.TryGetValue(
                produto.Id,
                out var quantidade)
                    ? quantidade
                    : 0m;

            if (produto.Itens.Count > 0)
            {
                return produto.Itens.Select(item => new
                {
                    ProdutoId = produto.Id,
                    ProdutoItemId = (int?)item.Id,
                    Codigo = produto.Codigo,
                    Nome = produto.Nome,
                    Descricao = item.Descricao,
                    CodigoBarras = item.CodigoBarras,
                    UnidadeBase = produto.UnidadeBase,
                    FatorConversao = item.FatorConversao,
                    Preco = item.PrecoVenda,
                    EstoqueDisponivel = estoque
                });
            }

            return new[]
            {
                new
                {
                    ProdutoId = produto.Id,
                    ProdutoItemId = (int?)null,
                    Codigo = produto.Codigo,
                    Nome = produto.Nome,
                    Descricao = produto.UnidadeBase,
                    CodigoBarras = (string?)null,
                    UnidadeBase = produto.UnidadeBase,
                    FatorConversao = 1m,
                    Preco = produto.PrecoVenda,
                    EstoqueDisponivel = estoque
                }
            };
        }).ToList();

        return new JsonResult(new
        {
            sucesso = true,
            mensagem = string.Empty,
            produtos = resultados
        });
    }

    private async Task<(
        Usuario? Usuario,
        global::s_tok.Models.Equipe? Equipe,
        global::s_tok.Models.Loja? Loja)> ObterContextoAsync()
    {
        var identityUserId = _userManager.GetUserId(User);

        if (string.IsNullOrWhiteSpace(identityUserId))
            return (null, null, null);

        var usuario = await _context.Usuarios
            .AsNoTracking()
            .Include(u => u.Pessoa)
                .ThenInclude(p => p!.Equipe)
                    .ThenInclude(e => e!.Loja)
            .SingleOrDefaultAsync(u =>
                u.IdentityUserId == identityUserId);

        var equipe = usuario?.Pessoa?.Equipe;
        var loja = equipe?.Loja;

        return (usuario, equipe, loja);
    }
}
