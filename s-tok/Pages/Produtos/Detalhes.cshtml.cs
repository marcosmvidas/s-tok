using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Produtos;

public class DetalhesModel(S_tokDbContext context) : PageModel
{
    public ProdutoDetalhe Produto { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var produto = await context.Produtos
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new ProdutoDetalhe
            {
                Id = p.Id,
                Codigo = p.Codigo,
                Nome = p.Nome,
                Categoria = p.Categoria != null ? p.Categoria.Nome : "—",
                Fornecedor = p.Fornecedor != null ? p.Fornecedor.Pessoa.Nome : "—",
                UnidadeBase = p.UnidadeBase,
                PrecoCusto = p.PrecoCusto,
                PrecoVenda = p.PrecoVenda,
                EstoqueMinimo = p.EstoqueMinimo,
                Ativo = p.Ativo,
                QuantidadeApresentacoes = p.Itens.Count
            })
            .FirstOrDefaultAsync();

        if (produto is null)
            return NotFound();

        Produto = produto;
        return Page();
    }

    public sealed class ProdutoDetalhe
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string Categoria { get; set; } = string.Empty;
        public string Fornecedor { get; set; } = string.Empty;
        public string UnidadeBase { get; set; } = string.Empty;
        public decimal PrecoCusto { get; set; }
        public decimal PrecoVenda { get; set; }
        public decimal EstoqueMinimo { get; set; }
        public bool Ativo { get; set; }
        public int QuantidadeApresentacoes { get; set; }
    }
}