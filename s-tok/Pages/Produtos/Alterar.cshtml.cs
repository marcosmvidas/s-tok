using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Produtos;

public class AlterarModel(S_tokDbContext context) : PageModel
{
    [BindProperty]
    public ProdutoInput Input { get; set; } = new();

    public SelectList Categorias { get; private set; } = null!;
    public SelectList Fornecedores { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var produto = await context.Produtos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (produto is null)
            return NotFound();

        Input = new ProdutoInput
        {
            Id = produto.Id,
            Codigo = produto.Codigo,
            Nome = produto.Nome,
            CategoriaId = produto.CategoriaId,
            FornecedorId = produto.FornecedorId,
            UnidadeBase = produto.UnidadeBase,
            PrecoCusto = produto.PrecoCusto,
            PrecoVenda = produto.PrecoVenda,
            EstoqueMinimo = produto.EstoqueMinimo,
            Ativo = produto.Ativo
        };

        await CarregarListasAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (id != Input.Id)
            return BadRequest();

        Input.Codigo = Input.Codigo?.Trim() ?? string.Empty;
        Input.Nome = Input.Nome?.Trim() ?? string.Empty;
        Input.UnidadeBase = Input.UnidadeBase?.Trim().ToUpperInvariant() ?? string.Empty;

        if (!ModelState.IsValid)
        {
            await CarregarListasAsync();
            return Page();
        }

        var produto = await context.Produtos
            .FirstOrDefaultAsync(p => p.Id == id);

        if (produto is null)
            return NotFound();

        var codigoNormalizado = Input.Codigo.ToUpperInvariant();
        if (await context.Produtos.AnyAsync(p =>
                p.Id != id && p.Codigo.ToUpper() == codigoNormalizado))
        {
            ModelState.AddModelError("Input.Codigo",
                "Já existe outro produto cadastrado com esse código.");
        }

        if (Input.CategoriaId.HasValue &&
            !await context.Categorias.AnyAsync(c => c.Id == Input.CategoriaId.Value))
        {
            ModelState.AddModelError("Input.CategoriaId", "A categoria selecionada não foi encontrada.");
        }

        if (Input.FornecedorId.HasValue &&
            !await context.Fornecedores.AnyAsync(f => f.Id == Input.FornecedorId.Value && f.Ativo))
        {
            ModelState.AddModelError("Input.FornecedorId", "Selecione um fornecedor ativo.");
        }

        if (!ModelState.IsValid)
        {
            await CarregarListasAsync();
            return Page();
        }

        produto.Codigo = Input.Codigo;
        produto.Nome = Input.Nome;
        produto.CategoriaId = Input.CategoriaId;
        produto.FornecedorId = Input.FornecedorId;
        produto.UnidadeBase = Input.UnidadeBase;
        produto.PrecoCusto = Input.PrecoCusto;
        produto.PrecoVenda = Input.PrecoVenda;
        produto.EstoqueMinimo = Input.EstoqueMinimo;
        produto.Ativo = Input.Ativo;

        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty,
                "Não foi possível atualizar o produto. Verifique os dados informados.");
            await CarregarListasAsync();
            return Page();
        }

        TempData["Sucesso"] = "Produto atualizado com sucesso.";
        return RedirectToPage("/Produtos/Index");
    }

    private async Task CarregarListasAsync()
    {
        Categorias = new SelectList(
            await context.Categorias.AsNoTracking()
                .OrderBy(c => c.Nome)
                .ToListAsync(),
            "Id", "Nome", Input.CategoriaId);

        Fornecedores = new SelectList(
            await context.Fornecedores.AsNoTracking()
                .Where(f => f.Ativo || f.Id == Input.FornecedorId)
                .OrderBy(f => f.Pessoa.Nome)
                .Select(f => new
                {
                    f.Id,
                    Nome = f.Pessoa.Nome + (f.Ativo ? string.Empty : " (inativo)")
                })
                .ToListAsync(),
            "Id", "Nome", Input.FornecedorId);
    }

    public sealed class ProdutoInput
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Informe o código do produto.")]
        [StringLength(40)]
        [Display(Name = "Código")]
        public string Codigo { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe o nome do produto.")]
        [StringLength(120)]
        [Display(Name = "Nome")]
        public string Nome { get; set; } = string.Empty;

        [Display(Name = "Categoria")]
        public int? CategoriaId { get; set; }

        [Display(Name = "Fornecedor")]
        public int? FornecedorId { get; set; }

        [Required(ErrorMessage = "Informe a unidade base.")]
        [StringLength(10)]
        [Display(Name = "Unidade")]
        public string UnidadeBase { get; set; } = "UN";

        [Range(typeof(decimal), "0", "9999999999999999.99",
            ErrorMessage = "O preço de custo não pode ser negativo.",
            ParseLimitsInInvariantCulture = true)]
        [Display(Name = "Preço de custo")]
        public decimal PrecoCusto { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999.99",
            ErrorMessage = "O preço de venda não pode ser negativo.",
            ParseLimitsInInvariantCulture = true)]
        [Display(Name = "Preço de venda")]
        public decimal PrecoVenda { get; set; }

        [Range(typeof(decimal), "0", "9999999999999999.999",
            ErrorMessage = "O estoque mínimo não pode ser negativo.",
            ParseLimitsInInvariantCulture = true)]
        [Display(Name = "Estoque mínimo")]
        public decimal EstoqueMinimo { get; set; }

        [Display(Name = "Produto ativo")]
        public bool Ativo { get; set; }
    }
}
