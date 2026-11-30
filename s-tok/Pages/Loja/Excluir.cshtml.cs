using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Loja;

public class ExcluirModel(S_tokDbContext context) : PageModel
{
    public IActionResult OnGet(int? id) =>
        RedirectToPage("/Loja/Index");

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var loja = await context.Lojas
            .FirstOrDefaultAsync(l => l.Id == id);

        if (loja is null)
        {
            TempData["Erro"] = "Loja não encontrada.";
            return RedirectToPage("/Loja/Index");
        }

        loja.Ativa = false;

        await context.SaveChangesAsync();

        TempData["Sucesso"] = "Loja inativada com sucesso.";
        return RedirectToPage("/Loja/Index");
    }
}