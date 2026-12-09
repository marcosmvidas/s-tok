using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Cliente;

public class AlterarModel(S_tokDbContext context) : PageModel
{
    [BindProperty]
    public AlterarInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var cliente = await context.Clientes
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.Ativo,
                c.Observacao
            })
            .FirstOrDefaultAsync();

        if (cliente is null)
            return NotFound();

        Input = new AlterarInput
        {
            Id = cliente.Id,
            Ativo = cliente.Ativo,
            Observacao = cliente.Observacao
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (id != Input.Id)
            return BadRequest();

        Input.Observacao = string.IsNullOrWhiteSpace(Input.Observacao)
            ? null
            : Input.Observacao.Trim();

        if (!ModelState.IsValid)
            return Page();

        var cliente = await context.Clientes
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cliente is null)
            return NotFound();

        // Os dados pessoais pertencem à entidade Pessoa e não são alterados
        // nesta tela para evitar efeitos colaterais em outros vínculos.
        cliente.Ativo = Input.Ativo;
        cliente.Observacao = Input.Observacao;

        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty,
                "Não foi possível atualizar o cliente. Verifique os dados e tente novamente.");
            return Page();
        }

        TempData["Sucesso"] = "Cliente atualizado com sucesso.";
        return RedirectToPage("/Cliente/Index");
    }

    public sealed class AlterarInput
    {
        public int Id { get; set; }

        [Display(Name = "Cliente ativo")]
        public bool Ativo { get; set; }

        [StringLength(250, ErrorMessage = "As observações devem ter no máximo 250 caracteres.")]
        [Display(Name = "Observações")]
        public string? Observacao { get; set; }
    }
}
