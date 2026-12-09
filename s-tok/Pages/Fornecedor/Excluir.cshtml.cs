using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Fornecedor;

public class ExcluirModel(S_tokDbContext context) : PageModel
{
    public IActionResult OnGet(int? id) => RedirectToPage("/Fornecedor/Index");

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var fornecedor = await context.Fornecedores
            .FirstOrDefaultAsync(f => f.Id == id);

        if (fornecedor is null)
        {
            TempData["Erro"] = "O fornecedor não foi encontrado.";
            return RedirectToPage("/Fornecedor/Index");
        }

        // Fornecedores podem estar vinculados a produtos e compras.
        // A exclusão é lógica para preservar o histórico e a integridade referencial.
        fornecedor.Ativo = false;
        await context.SaveChangesAsync();

        TempData["Sucesso"] = "Fornecedor desativado com sucesso.";
        return RedirectToPage("/Fornecedor/Index");
    }
}