using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Produtos;

public class RegistroModel(S_tokDbContext context) : PageModel
{
    [BindProperty]
    public ProdutoInput Input { get; set; } = new();

    public SelectList Categorias { get; private set; } = null!;
    public SelectList Fornecedores { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        await CarregarListasAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        NormalizarEntrada();

        if (!ModelState.IsValid)
        {
            await CarregarListasAsync();
            return Page();
        }

        var codigoNormalizado = Input.Codigo.ToUpperInvariant();
        if (await context.Produtos.AnyAsync(p => p.Codigo.ToUpper() == codigoNormalizado))
        {
            ModelState.AddModelError("Input.Codigo",
                "Já existe um produto cadastrado com esse código.");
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

        context.Produtos.Add(new Produto
        {
            Codigo = Input.Codigo,
            Nome = Input.Nome,
            CategoriaId = Input.CategoriaId,
            FornecedorId = Input.FornecedorId,
            UnidadeBase = Input.UnidadeBase,
            PrecoCusto = Input.PrecoCusto,
            PrecoVenda = Input.PrecoVenda,
            EstoqueMinimo = Input.EstoqueMinimo,
            Ativo = Input.Ativo
        });

        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty,
                "Não foi possível cadastrar o produto. Verifique os dados informados.");
            await CarregarListasAsync();
            return Page();
        }

        TempData["Sucesso"] = "Produto cadastrado com sucesso.";
        return RedirectToPage("/Produtos/Index");
    }

    private void NormalizarEntrada()
    {
        Input.Codigo = Input.Codigo?.Trim() ?? string.Empty;
        Input.Nome = Input.Nome?.Trim() ?? string.Empty;
        Input.UnidadeBase = Input.UnidadeBase?.Trim().ToUpperInvariant() ?? string.Empty;
    }

    private async Task CarregarListasAsync()
    {
        Categorias = new SelectList(
            await context.Categorias
                .AsNoTracking()
                .OrderBy(c => c.Nome)
                .ToListAsync(),
            "Id", "Nome", Input.CategoriaId);

        Fornecedores = new SelectList(
            await context.Fornecedores
                .AsNoTracking()
                .Where(f => f.Ativo)
                .OrderBy(f => f.Pessoa.Nome)
                .Select(f => new { f.Id, Nome = f.Pessoa.Nome })
                .ToListAsync(),
            "Id", "Nome", Input.FornecedorId);
    }

    public sealed class ProdutoInput
    {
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
        public bool Ativo { get; set; } = true;
    }
}
