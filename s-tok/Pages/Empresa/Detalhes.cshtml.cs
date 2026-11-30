using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Empresa;

public class DetalhesModel(S_tokDbContext context) : PageModel
{
    public s_tok.Models.Empresa Empresa { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var empresa = await context.Empresas
            .AsNoTracking()
            .Include(e => e.Pessoa)
                .ThenInclude(p => p.Documento)
            .Include(e => e.EmpresaMatriz)
                .ThenInclude(m => m!.Pessoa)
            .Include(e => e.Lojas)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (empresa is null)
            return NotFound();

        Empresa = empresa;
        return Page();
    }
}