using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Loja;

public class DetalhesModel(S_tokDbContext context) : PageModel
{
    public s_tok.Models.Loja Loja { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var loja = await context.Lojas
            .AsNoTracking()
            .Include(l => l.Empresa)
                .ThenInclude(e => e!.Pessoa)
            .Include(l => l.Equipes)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (loja is null)
            return NotFound();

        Loja = loja;
        return Page();
    }
}
