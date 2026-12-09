using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Cliente;

public class DetalhesModel(S_tokDbContext context) : PageModel
{
    public ClienteDetalhe Cliente { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var cliente = await context.Clientes
            .AsNoTracking()
            .Include(c => c.Pessoa)
                .ThenInclude(p => p.Documento)
            .Include(c => c.Pessoa)
                .ThenInclude(p => p.Contatos)
            .Include(c => c.Pessoa)
                .ThenInclude(p => p.Enderecos)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cliente is null)
            return NotFound();

        Cliente = new ClienteDetalhe
        {
            Id = cliente.Id,
            Nome = cliente.Pessoa.Nome,
            Documento = cliente.Pessoa.Documento?.Numero ?? "—",
            Contatos = cliente.Pessoa.Contatos
                .OrderBy(c => c.Tipo)
                .Select(c => c.Valor)
                .ToList(),
            Enderecos = cliente.Pessoa.Enderecos
                .OrderByDescending(e => e.Principal)
                .Select(e => $"{e.Logradouro}, {e.Numero} - {e.Bairro}, {e.Cidade}/{e.Uf}")
                .ToList(),
            Ativo = cliente.Ativo,
            Observacao = cliente.Observacao
        };

        return Page();
    }

    public sealed class ClienteDetalhe
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Documento { get; set; } = string.Empty;
        public List<string> Contatos { get; set; } = [];
        public List<string> Enderecos { get; set; } = [];
        public bool Ativo { get; set; }
        public string? Observacao { get; set; }
    }
}
