
using System.Globalization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Estoque;

public class IndexModel : PageModel
{
    private readonly S_tokDbContext _context;

    public IndexModel(S_tokDbContext context)
    {
        _context = context;
    }

    public List<EstoqueListagemItem> Estoques { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var saldos = await _context.Estoques
            .AsNoTracking()
            .Include(e => e.Produto)
            .Include(e => e.Loja)
            .OrderBy(e => e.Produto.Nome)
            .ThenBy(e => e.Loja.Nome)
            .ToListAsync();

        var cultura = CultureInfo.GetCultureInfo("pt-BR");

        Estoques = saldos.Select(e => new EstoqueListagemItem
        {
            Id = e.Id,
            Codigo = e.Produto.Codigo,
            Produto = e.Produto.Nome,
            Loja = e.Loja.Nome,
            Quantidade = $"{e.Quantidade.ToString("N3", cultura)} {e.Produto.UnidadeBase}",
            EstoqueMinimo = e.Produto.EstoqueMinimo,
            Situacao = ObterSituacao(
                e.Quantidade,
                e.Produto.EstoqueMinimo)
        }).ToList();
    }

    private static string ObterSituacao(
        decimal quantidade,
        decimal estoqueMinimo)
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
