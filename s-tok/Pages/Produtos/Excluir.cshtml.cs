using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Produtos;

public class ExcluirModel(S_tokDbContext context) : PageModel
{
    public IActionResult OnGet(int? id) => RedirectToPage("/Produtos/Index");

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var produto = await context.Produtos
            .FirstOrDefaultAsync(p => p.Id == id);

        if (produto is null)
        {
            TempData["Erro"] = "O produto não foi encontrado.";
            return RedirectToPage("/Produtos/Index");
        }

        // Produtos podem possuir estoque, movimentações, compras e vendas.
        // A desativação preserva o histórico e evita violar chaves estrangeiras.
        produto.Ativo = false;
        await context.SaveChangesAsync();

        TempData["Sucesso"] = "Produto desativado com sucesso.";
        return RedirectToPage("/Produtos/Index");
    }
}