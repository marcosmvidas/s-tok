using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Fornecedor;

public class AlterarModel(S_tokDbContext context) : PageModel
{
    [BindProperty]
    public AlterarInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var fornecedor = await context.Fornecedores
            .AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => new
            {
                f.Id,
                f.PessoaId,
                Nome = f.Pessoa.Nome,
                f.Ativo,
                f.Observacao
            })
            .FirstOrDefaultAsync();

        if (fornecedor is null)
            return NotFound();

        Input = new AlterarInput
        {
            Id = fornecedor.Id,
            PessoaId = fornecedor.PessoaId,
            Nome = fornecedor.Nome,
            Ativo = fornecedor.Ativo,
            Observacao = fornecedor.Observacao
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (id != Input.Id)
            return BadRequest();

        Input.Nome = Input.Nome?.Trim() ?? string.Empty;
        Input.Observacao = string.IsNullOrWhiteSpace(Input.Observacao)
            ? null
            : Input.Observacao.Trim();

        if (!ModelState.IsValid)
            return Page();

        var fornecedor = await context.Fornecedores
            .Include(f => f.Pessoa)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (fornecedor is null)
            return NotFound();

        fornecedor.Pessoa.Nome = Input.Nome;
        fornecedor.Ativo = Input.Ativo;
        fornecedor.Observacao = Input.Observacao;

        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty,
                "Não foi possível atualizar o fornecedor. Verifique os dados e tente novamente.");
            return Page();
        }

        TempData["Sucesso"] = "Fornecedor atualizado com sucesso.";
        return RedirectToPage("/Fornecedor/Index");
    }

    public sealed class AlterarInput
    {
        public int Id { get; set; }
        public int PessoaId { get; set; }

        [Required(ErrorMessage = "Informe o nome ou razão social.")]
        [StringLength(150, ErrorMessage = "O nome deve ter no máximo 150 caracteres.")]
        [Display(Name = "Nome / Razão social")]
        public string Nome { get; set; } = string.Empty;

        [Display(Name = "Fornecedor ativo")]
        public bool Ativo { get; set; }

        [StringLength(250)]
        [Display(Name = "Observações")]
        public string? Observacao { get; set; }
    }
}