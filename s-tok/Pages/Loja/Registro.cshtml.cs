using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Loja;

public class RegistroModel(S_tokDbContext context) : PageModel
{
    [BindProperty]
    public LojaInput Input { get; set; } = new();

    public List<SelectListItem> Empresas { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id.HasValue)
        {
            var loja = await context.Lojas
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.Id == id.Value);

            if (loja is null)
                return NotFound();

            Input = new LojaInput
            {
                Id = loja.Id,
                Nome = loja.Nome,
                EmpresaId = loja.EmpresaId,
                Ativa = loja.Ativa
            };
        }

        await CarregarEmpresasAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        if (id.HasValue && id.Value != Input.Id)
            return BadRequest();

        if (!id.HasValue && Input.Id != 0)
            return BadRequest();

        Input.Nome = Input.Nome?.Trim() ?? "";

        if (!ModelState.IsValid)
        {
            await CarregarEmpresasAsync();
            return Page();
        }

        var empresaValida = await context.Empresas.AnyAsync(e =>
            e.Id == Input.EmpresaId && e.Ativa);

        if (!empresaValida)
        {
            ModelState.AddModelError(
                "Input.EmpresaId",
                "Selecione uma empresa ativa.");

            await CarregarEmpresasAsync();
            return Page();
        }

        var nomeDuplicado = await context.Lojas.AnyAsync(l =>
            l.Nome.ToUpper() == Input.Nome.ToUpper() &&
            l.Id != Input.Id);

        if (nomeDuplicado)
        {
            ModelState.AddModelError(
                "Input.Nome",
                "Já existe uma loja com este nome.");

            await CarregarEmpresasAsync();
            return Page();
        }

        s_tok.Models.Loja loja;

        if (id.HasValue)
        {
            loja = await context.Lojas
                .FirstOrDefaultAsync(l => l.Id == id.Value)
                ?? throw new InvalidOperationException("Loja não encontrada.");

            loja.Nome = Input.Nome;
            loja.EmpresaId = Input.EmpresaId;
            loja.Ativa = Input.Ativa;
        }
        else
        {
            loja = new s_tok.Models.Loja
            {
                Nome = Input.Nome,
                EmpresaId = Input.EmpresaId,
                Ativa = Input.Ativa
            };

            context.Lojas.Add(loja);
        }

        try
        {
            await context.SaveChangesAsync();

            TempData["Sucesso"] = id.HasValue
                ? "Loja atualizada com sucesso."
                : "Loja cadastrada com sucesso.";

            return RedirectToPage("/Loja/Index");
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Não foi possível salvar a loja. Verifique os dados informados.");

            await CarregarEmpresasAsync();
            return Page();
        }
    }

    private async Task CarregarEmpresasAsync()
    {
        Empresas = await context.Empresas
            .AsNoTracking()
            .Where(e => e.Ativa)
            .OrderBy(e => e.Pessoa.Nome)
            .Select(e => new SelectListItem
            {
                Value = e.Id.ToString(),
                Text = e.Pessoa.Nome
            })
            .ToListAsync();
    }

    public sealed class LojaInput
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Informe o nome da loja.")]
        [StringLength(100)]
        [Display(Name = "Nome da loja")]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "Selecione a empresa.")]
        [Display(Name = "Empresa responsável")]
        public int? EmpresaId { get; set; }

        [Display(Name = "Loja ativa")]
        public bool Ativa { get; set; } = true;
    }
}