using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Fornecedor;

public class DetalhesModel(S_tokDbContext context) : PageModel
{
    public FornecedorDetalhe Fornecedor { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var fornecedor = await context.Fornecedores
            .AsNoTracking()
            .Where(f => f.Id == id)
            .Select(f => new FornecedorDetalhe
            {
                Id = f.Id,
                PessoaId = f.PessoaId,
                Nome = f.Pessoa.Nome,
                Documento = f.Pessoa.Documento != null
                    ? f.Pessoa.Documento.Numero
                    : "—",
                Contatos = f.Pessoa.Contatos
                    .OrderBy(c => c.Tipo)
                    .Select(c => c.Valor)
                    .ToList(),
                Enderecos = f.Pessoa.Enderecos
                    .OrderByDescending(e => e.Principal)
                    .Select(e => $"{e.Logradouro}, {e.Numero} - {e.Bairro}, {e.Cidade}/{e.Uf}")
                    .ToList(),
                Ativo = f.Ativo,
                Observacao = f.Observacao
            })
            .FirstOrDefaultAsync();

        if (fornecedor is null)
            return NotFound();

        Fornecedor = fornecedor;
        return Page();
    }

    public sealed class FornecedorDetalhe
    {
        public int Id { get; set; }
        public int PessoaId { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Documento { get; set; } = string.Empty;
        public List<string> Contatos { get; set; } = [];
        public List<string> Enderecos { get; set; } = [];
        public bool Ativo { get; set; }
        public string? Observacao { get; set; }
    }
}