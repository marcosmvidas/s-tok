using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.PontoVenda;

[Authorize(Roles = "SuperAdmin,Admin")]
public class IndexModel(S_tokDbContext context) : PageModel
{
    public List<PontoVendaItem> PontosVenda { get; private set; } = [];

    public async Task OnGetAsync()
    {
        PontosVenda = await context.PontosVenda
            .AsNoTracking()
            .OrderBy(x => x.Loja.Nome)
            .ThenBy(x => x.Codigo)
            .Select(x => new PontoVendaItem
            {
                Id = x.Id,
                Codigo = x.Codigo,
                Nome = x.Nome,
                Loja = x.Loja.Nome,
                Ativo = x.Ativo,
                TotalSessoes = x.CaixaSessoes.Count
            })
            .ToListAsync();
    }

    public sealed class PontoVendaItem
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nome { get; set; } = string.Empty;
        public string Loja { get; set; } = string.Empty;
        public bool Ativo { get; set; }
        public int TotalSessoes { get; set; }
    }
}
