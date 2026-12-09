using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Cliente;

public class ExcluirModel(S_tokDbContext context) : PageModel
{
    public IActionResult OnGet(int? id) => RedirectToPage("/Cliente/Index");

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var cliente = await context.Clientes
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cliente is null)
        {
            TempData["Erro"] = "O cliente não foi encontrado.";
            return RedirectToPage("/Cliente/Index");
        }

        // Desativação lógica: preserva vendas, vínculos e histórico do cliente.
        cliente.Ativo = false;
        await context.SaveChangesAsync();

        TempData["Sucesso"] = "Cliente desativado com sucesso.";
        return RedirectToPage("/Cliente/Index");
    }
}
