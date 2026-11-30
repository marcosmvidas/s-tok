using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Loja;

public class IndexModel(S_tokDbContext context) : PageModel
{
    public List<LojaListagemItem> Lojas { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Lojas = await context.Lojas
            .AsNoTracking()
            .Include(l => l.Empresa)
                .ThenInclude(e => e!.Pessoa)
            .OrderBy(l => l.Nome)
            .Select(l => new LojaListagemItem
            {
                Id = l.Id,
                Nome = l.Nome,
                Empresa = l.Empresa != null
                    ? l.Empresa.Pessoa.Nome
                    : "Empresa não vinculada",
                Ativa = l.Ativa
            })
            .ToListAsync();
    }

    public sealed class LojaListagemItem
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Empresa { get; set; } = string.Empty;
        public bool Ativa { get; set; }
    }
}