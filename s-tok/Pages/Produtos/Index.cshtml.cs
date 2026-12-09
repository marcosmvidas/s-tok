using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Pages.Shared;

namespace s_tok.Pages.Produtos
{
    public class IndexModel : PageModel
    {
        private readonly S_tokDbContext _context;

        public IndexModel(S_tokDbContext context)
        {
            _context = context;
        }

        public List<ProdutoListagemItem> Produtos { get; private set; } = [];
        public PaginacaoModel Paginacao { get; private set; } = new();

        public async Task OnGetAsync(int pagina = 1)
        {
            var consulta = _context.Produtos
                .AsNoTracking()
                .Where(p => p.Ativo)
                .Include(p => p.Categoria)
                .Include(p => p.Fornecedor)
                    .ThenInclude(f => f!.Pessoa)
                .OrderBy(p => p.Nome)
                .ThenBy(p => p.Id);

            var resultado = await PaginacaoHelper.PaginarAsync(consulta, pagina);
            var produtoIds = resultado.Itens
                .Select(p => p.Id)
                .ToList();

            // O SQLite pode não traduzir a soma decimal para todos os mapeamentos.
            // Buscamos somente os saldos dos produtos desta página e somamos em memória.
            var saldos = (await _context.Estoques
                    .AsNoTracking()
                    .Where(e => produtoIds.Contains(e.ProdutoId))
                    .Select(e => new { e.ProdutoId, e.Quantidade })
                    .ToListAsync())
                .GroupBy(e => e.ProdutoId)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantidade));

            Produtos = resultado.Itens.Select(p => new ProdutoListagemItem
            {
                Id = p.Id,
                Codigo = p.Codigo,
                Nome = p.Nome,
                Categoria = p.Categoria?.Nome ?? "-",
                Fornecedor = p.Fornecedor?.Pessoa.Nome ?? "-",
                PrecoCusto = p.PrecoCusto,
                PrecoVenda = p.PrecoVenda,
                Estoque = (saldos.TryGetValue(p.Id, out var saldo) ? saldo : 0m).ToString("0.###")
            }).ToList();

            Paginacao = resultado.Paginacao;
        }
    }
}