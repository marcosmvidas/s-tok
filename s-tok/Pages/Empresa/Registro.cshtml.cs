using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Models.Enums;

namespace s_tok.Pages.Empresa;

public class RegistroModel(S_tokDbContext context) : PageModel
{
    [BindProperty]
    public EmpresaInput Input { get; set; } = new();

    public List<SelectListItem> Matrizes { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id.HasValue)
        {
            var empresa = await context.Empresas
                .AsNoTracking()
                .Include(e => e.Pessoa)
                    .ThenInclude(p => p.Documento)
                .FirstOrDefaultAsync(e => e.Id == id.Value);

            if (empresa is null)
                return NotFound();

            Input = new EmpresaInput
            {
                Id = empresa.Id,
                RazaoSocial = empresa.Pessoa.Nome,
                NomeFantasia = empresa.NomeFantasia,
                Cnpj = empresa.Pessoa.Documento?.Numero ?? "",
                InscricaoEstadual = empresa.InscricaoEstadual,
                InscricaoMunicipal = empresa.InscricaoMunicipal,
                EmpresaMatrizId = empresa.EmpresaMatrizId,
                Ativa = empresa.Ativa
            };
        }

        await CarregarMatrizesAsync(id);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        if (id.HasValue && id.Value != Input.Id)
            return BadRequest();

        if (!id.HasValue && Input.Id != 0)
            return BadRequest();

        Input.RazaoSocial = Input.RazaoSocial?.Trim() ?? "";
        Input.NomeFantasia = TextoOuNull(Input.NomeFantasia);
        Input.Cnpj = new string((Input.Cnpj ?? "")
            .Where(char.IsDigit).ToArray());

        if (Input.Cnpj.Length != 14)
            ModelState.AddModelError("Input.Cnpj", "Informe um CNPJ válido com 14 dígitos.");

        if (!ModelState.IsValid)
        {
            await CarregarMatrizesAsync(id);
            return Page();
        }

        var cnpjDuplicado = await context.Documentos.AnyAsync(d =>
            d.Tipo == TipoDocumento.Cnpj &&
            d.Numero == Input.Cnpj &&
            (id == null || d.PessoaId != context.Empresas
                .Where(e => e.Id == id.Value)
                .Select(e => e.PessoaId)
                .FirstOrDefault()));

        if (cnpjDuplicado)
        {
            ModelState.AddModelError("Input.Cnpj", "Este CNPJ já está cadastrado.");
            await CarregarMatrizesAsync(id);
            return Page();
        }

        if (Input.EmpresaMatrizId.HasValue)
        {
            var matrizValida = await context.Empresas.AnyAsync(e =>
                e.Id == Input.EmpresaMatrizId.Value &&
                e.EmpresaMatrizId == null &&
                e.Ativa &&
                e.Id != Input.Id);

            if (!matrizValida)
            {
                ModelState.AddModelError(
                    "Input.EmpresaMatrizId",
                    "Selecione uma empresa matriz válida e ativa.");

                await CarregarMatrizesAsync(id);
                return Page();
            }
        }

        s_tok.Models.Empresa empresa;

        if (id.HasValue)
        {
            empresa = await context.Empresas
                .Include(e => e.Pessoa)
                    .ThenInclude(p => p.Documento)
                .Include(e => e.Filiais)
                .FirstOrDefaultAsync(e => e.Id == id.Value)
                ?? throw new InvalidOperationException("Empresa não encontrada.");

            if (empresa.Filiais.Any() && Input.EmpresaMatrizId.HasValue)
            {
                ModelState.AddModelError(
                    "Input.EmpresaMatrizId",
                    "Uma matriz que possui filiais não pode ser transformada em filial.");

                await CarregarMatrizesAsync(id);
                return Page();
            }

            empresa.Pessoa.Nome = Input.RazaoSocial;
            empresa.NomeFantasia = Input.NomeFantasia;
            empresa.InscricaoEstadual = TextoOuNull(Input.InscricaoEstadual);
            empresa.InscricaoMunicipal = TextoOuNull(Input.InscricaoMunicipal);
            empresa.EmpresaMatrizId = Input.EmpresaMatrizId;
            empresa.Ativa = Input.Ativa;

            if (empresa.Pessoa.Documento is null)
            {
                empresa.Pessoa.Documento = new s_tok.Models.Documento
                {
                    Tipo = TipoDocumento.Cnpj,
                    Numero = Input.Cnpj
                };
            }
            else
            {
                empresa.Pessoa.Documento.Tipo = TipoDocumento.Cnpj;
                empresa.Pessoa.Documento.Numero = Input.Cnpj;
            }
        }
        else
        {
            var pessoa = new s_tok.Models.Pessoa
            {
                Nome = Input.RazaoSocial,
                CriadoEm = DateTime.UtcNow,
                Documento = new s_tok.Models.Documento
                {
                    Tipo = TipoDocumento.Cnpj,
                    Numero = Input.Cnpj
                }
            };

            empresa = new s_tok.Models.Empresa
            {
                Pessoa = pessoa,
                NomeFantasia = Input.NomeFantasia,
                InscricaoEstadual = TextoOuNull(Input.InscricaoEstadual),
                InscricaoMunicipal = TextoOuNull(Input.InscricaoMunicipal),
                EmpresaMatrizId = Input.EmpresaMatrizId,
                Ativa = Input.Ativa
            };

            context.Empresas.Add(empresa);
        }

        try
        {
            await context.SaveChangesAsync();

            TempData["Sucesso"] = id.HasValue
                ? "Empresa atualizada com sucesso."
                : "Empresa cadastrada com sucesso.";

            return RedirectToPage("/Empresa/Index");
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Não foi possível salvar a empresa. Verifique se o CNPJ já está cadastrado.");

            await CarregarMatrizesAsync(id);
            return Page();
        }
    }

    private async Task CarregarMatrizesAsync(int? id)
    {
        Matrizes = await context.Empresas
            .AsNoTracking()
            .Where(e =>
                e.EmpresaMatrizId == null &&
                e.Ativa &&
                (!id.HasValue || e.Id != id.Value))
            .OrderBy(e => e.Pessoa.Nome)
            .Select(e => new SelectListItem
            {
                Value = e.Id.ToString(),
                Text = e.Pessoa.Nome
            })
            .ToListAsync();
    }

    private static string? TextoOuNull(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    public sealed class EmpresaInput
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Informe a razão social.")]
        [StringLength(150)]
        [Display(Name = "Razão social")]
        public string RazaoSocial { get; set; } = string.Empty;

        [StringLength(150)]
        [Display(Name = "Nome fantasia")]
        public string? NomeFantasia { get; set; }

        [Required(ErrorMessage = "Informe o CNPJ.")]
        [Display(Name = "CNPJ")]
        public string Cnpj { get; set; } = string.Empty;

        [StringLength(30)]
        [Display(Name = "Inscrição estadual")]
        public string? InscricaoEstadual { get; set; }

        [StringLength(30)]
        [Display(Name = "Inscrição municipal")]
        public string? InscricaoMunicipal { get; set; }

        [Display(Name = "Empresa matriz")]
        public int? EmpresaMatrizId { get; set; }

        [Display(Name = "Empresa ativa")]
        public bool Ativa { get; set; } = true;
    }
}