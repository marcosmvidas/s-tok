using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Empresa;

public class ExcluirModel(S_tokDbContext context) : PageModel
{
    public IActionResult OnGet(int? id) =>
        RedirectToPage("/Empresa/Index");

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var empresa = await context.Empresas
            .FirstOrDefaultAsync(e => e.Id == id);

        if (empresa is null)
        {
            TempData["Erro"] = "Empresa não encontrada.";
            return RedirectToPage("/Empresa/Index");
        }

        var possuiLojasAtivas = await context.Lojas
            .AnyAsync(l => l.EmpresaId == id && l.Ativa);

        var possuiFiliaisAtivas = await context.Empresas
            .AnyAsync(e => e.EmpresaMatrizId == id && e.Ativa);

        if (possuiLojasAtivas || possuiFiliaisAtivas)
        {
            TempData["Erro"] =
                "Não é possível inativar esta empresa enquanto houver lojas ou filiais ativas.";

            return RedirectToPage("/Empresa/Index");
        }

        empresa.Ativa = false;
        await context.SaveChangesAsync();

        TempData["Sucesso"] = "Empresa inativada com sucesso.";
        return RedirectToPage("/Empresa/Index");
    }
}