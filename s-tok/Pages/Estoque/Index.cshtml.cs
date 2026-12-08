using System.Globalization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Pages.Shared;

namespace s_tok.Pages.Estoque;

public class IndexModel : PageModel
{
    private readonly S_tokDbContext _context;

    public IndexModel(S_tokDbContext context)
    {
        _context = context;
    }

    public List<EstoqueListagemItem> Estoques { get; private set; } = [];
    public PaginacaoModel Paginacao { get; private set; } = new();

    public async Task OnGetAsync(int pagina = 1)
    {
        var consulta = _context.Estoques
            .AsNoTracking()
            .Include(e => e.Produto)
            .Include(e => e.Loja)
            .OrderBy(e => e.Produto.Nome)
            .ThenBy(e => e.Loja.Nome)
            .ThenBy(e => e.Id);

        var resultado = await PaginacaoHelper.PaginarAsync(consulta, pagina);
        var cultura = CultureInfo.GetCultureInfo("pt-BR");

        Estoques = resultado.Itens.Select(e => new EstoqueListagemItem
        {
            Id = e.Id,
            Codigo = e.Produto.Codigo,
            Produto = e.Produto.Nome,
            Loja = e.Loja.Nome,
            Quantidade = $"{e.Quantidade.ToString("N3", cultura)} {e.Produto.UnidadeBase}",
            EstoqueMinimo = e.Produto.EstoqueMinimo,
            Situacao = ObterSituacao(e.Quantidade, e.Produto.EstoqueMinimo)
        }).ToList();

        Paginacao = resultado.Paginacao;
    }

    private static string ObterSituacao(decimal quantidade, decimal estoqueMinimo)
    {
        if (quantidade <= 0)
            return "Sem estoque";

        if (quantidade <= estoqueMinimo)
            return "Estoque baixo";

        return "Normal";
    }

    public sealed class EstoqueListagemItem
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Produto { get; set; } = string.Empty;
        public string Loja { get; set; } = string.Empty;
        public string Quantidade { get; set; } = string.Empty;
        public decimal EstoqueMinimo { get; set; }
        public string Situacao { get; set; } = string.Empty;
    }
}