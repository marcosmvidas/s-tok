using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.PontoVenda;

[Authorize(Roles = "SuperAdmin,Admin")]
public class RegistroModel(S_tokDbContext context) : PageModel
{
    [BindProperty]
    public PontoVendaInput Input { get; set; } = new();

    public List<SelectListItem> Lojas { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id.HasValue)
        {
            var ponto = await context.PontosVenda
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id.Value);

            if (ponto is null)
                return NotFound();

            Input = new PontoVendaInput
            {
                Id = ponto.Id,
                LojaId = ponto.LojaId,
                Codigo = ponto.Codigo,
                Nome = ponto.Nome,
                Ativo = ponto.Ativo
            };
        }

        await CarregarLojasAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        if (id.HasValue && id.Value != Input.Id)
            return BadRequest();

        if (!id.HasValue && Input.Id != 0)
            return BadRequest();

        Input.Codigo = Input.Codigo?.Trim() ?? string.Empty;
        Input.Nome = Input.Nome?.Trim() ?? string.Empty;

        if (!ModelState.IsValid)
        {
            await CarregarLojasAsync();
            return Page();
        }

        var lojaAtiva = await context.Lojas
            .AnyAsync(x => x.Id == Input.LojaId && x.Ativa);

        if (!lojaAtiva)
        {
            ModelState.AddModelError("Input.LojaId", "Selecione uma loja ativa.");
            await CarregarLojasAsync();
            return Page();
        }

        var codigoDuplicado = await context.PontosVenda.AnyAsync(x =>
            x.LojaId == Input.LojaId
            && x.Codigo.ToUpper() == Input.Codigo.ToUpper()
            && x.Id != Input.Id);

        if (codigoDuplicado)
        {
            ModelState.AddModelError(
                "Input.Codigo",
                "Já existe um ponto de venda com este código nesta loja.");
            await CarregarLojasAsync();
            return Page();
        }

        s_tok.Models.PontoVenda ponto;

        if (id.HasValue)
        {
            ponto = await context.PontosVenda
                .Include(x => x.CaixaSessoes)
                .FirstOrDefaultAsync(x => x.Id == id.Value)
                ?? throw new InvalidOperationException("Ponto de venda não encontrado.");

            if (ponto.LojaId != Input.LojaId && ponto.CaixaSessoes.Count > 0)
            {
                ModelState.AddModelError(
                    "Input.LojaId",
                    "Não é permitido transferir um PDV que já possui histórico de sessões.");
                await CarregarLojasAsync();
                return Page();
            }

            ponto.LojaId = Input.LojaId;
            ponto.Codigo = Input.Codigo;
            ponto.Nome = Input.Nome;
            ponto.Ativo = Input.Ativo;
        }
        else
        {
            ponto = new s_tok.Models.PontoVenda
            {
                LojaId = Input.LojaId,
                Codigo = Input.Codigo,
                Nome = Input.Nome,
                Ativo = Input.Ativo
            };

            context.PontosVenda.Add(ponto);
        }

        try
        {
            await context.SaveChangesAsync();
            TempData["Sucesso"] = id.HasValue
                ? "Ponto de venda atualizado com sucesso."
                : "Ponto de venda cadastrado com sucesso.";

            return RedirectToPage("/PontoVenda/Index");
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Não foi possível salvar o ponto de venda. Verifique se o código já está cadastrado.");
            await CarregarLojasAsync();
            return Page();
        }
    }

    private async Task CarregarLojasAsync()
    {
        Lojas = await context.Lojas
            .AsNoTracking()
            .Where(x => x.Ativa)
            .OrderBy(x => x.Nome)
            .Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.Nome
            })
            .ToListAsync();
    }

    public sealed class PontoVendaInput
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Selecione a loja.")]
        [Range(1, int.MaxValue, ErrorMessage = "Selecione uma loja válida.")]
        [Display(Name = "Loja")]
        public int LojaId { get; set; }

        [Required(ErrorMessage = "Informe o código do PDV.")]
        [StringLength(20, ErrorMessage = "O código deve ter no máximo 20 caracteres.")]
        [Display(Name = "Código do PDV")]
        public string Codigo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe o nome do PDV.")]
        [StringLength(100, ErrorMessage = "O nome deve ter no máximo 100 caracteres.")]
        [Display(Name = "Nome / identificação")]
        public string Nome { get; set; } = string.Empty;

        [Display(Name = "PDV ativo")]
        public bool Ativo { get; set; } = true;
    }
}
