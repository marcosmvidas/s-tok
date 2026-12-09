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
            .Include(f => f.Pessoa)
                .ThenInclude(p => p.Documento)
            .Include(f => f.Pessoa)
                .ThenInclude(p => p.Contatos)
            .Include(f => f.Pessoa)
                .ThenInclude(p => p.Enderecos)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (fornecedor is null)
            return NotFound();

        Fornecedor = new FornecedorDetalhe
        {
            Id = fornecedor.Id,
            PessoaId = fornecedor.PessoaId,
            Nome = fornecedor.Pessoa.Nome,
            Documento = fornecedor.Pessoa.Documento?.Numero ?? "—",
            Contatos = fornecedor.Pessoa.Contatos
                .OrderBy(c => c.Tipo)
                .Select(c => c.Valor)
                .ToList(),
            Enderecos = fornecedor.Pessoa.Enderecos
                .OrderByDescending(e => e.Principal)
                .Select(e => $"{e.Logradouro}, {e.Numero} - {e.Bairro}, {e.Cidade}/{e.Uf}")
                .ToList(),
            Ativo = fornecedor.Ativo,
            Observacao = fornecedor.Observacao
        };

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