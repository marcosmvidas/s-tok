using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Models.Enums;
using s_tok.Pages.Shared;

namespace s_tok.Pages.Compras;

public class IndexModel : PageModel
{
    private readonly S_tokDbContext _context;

    public IndexModel(S_tokDbContext context)
    {
        _context = context;
    }

    public List<CompraListagemItem> Compras { get; private set; } = [];
    public PaginacaoModel Paginacao { get; private set; } = new();

    public async Task OnGetAsync(int pagina = 1)
    {
        var consulta = _context.Compras
            .AsNoTracking()
            .Include(c => c.Fornecedor)
                .ThenInclude(f => f.Pessoa)
            .Include(c => c.Loja)
            .OrderByDescending(c => c.DataCompra)
            .ThenByDescending(c => c.Id);

        var resultado = await PaginacaoHelper.PaginarAsync(consulta, pagina);

        Compras = resultado.Itens.Select(c => new CompraListagemItem
        {
            Id = c.Id,
            Fornecedor = c.Fornecedor.Pessoa.Nome,
            Loja = c.Loja.Nome,
            DataCompra = c.DataCompra.ToLocalTime().ToString("dd/MM/yyyy"),
            NumeroNota = string.IsNullOrWhiteSpace(c.NumeroNota)
                ? "—"
                : c.NumeroNota,
            Total = c.Total,
            Status = ObterStatus(c.Status)
        }).ToList();

        Paginacao = resultado.Paginacao;
    }

    private static string ObterStatus(StatusCompra status) =>
        status switch
        {
            StatusCompra.Pendente => "Pendente",
            StatusCompra.Recebida => "Recebida",
            StatusCompra.Cancelada => "Cancelada",
            _ => status.ToString()
        };

    public sealed class CompraListagemItem
    {
        public int Id { get; set; }
        public string Fornecedor { get; set; } = string.Empty;
        public string Loja { get; set; } = string.Empty;
        public string DataCompra { get; set; } = string.Empty;
        public string NumeroNota { get; set; } = string.Empty;
        public decimal Total { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}