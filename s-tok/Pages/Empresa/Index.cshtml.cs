using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;

namespace s_tok.Pages.Empresa;

public class IndexModel(S_tokDbContext context) : PageModel
{
    public List<EmpresaListagemItem> Empresas { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Empresas = await context.Empresas
            .AsNoTracking()
            .Include(e => e.Pessoa)
                .ThenInclude(p => p.Documento)
            .Include(e => e.EmpresaMatriz)
            .OrderBy(e => e.Pessoa.Nome)
            .Select(e => new EmpresaListagemItem
            {
                Id = e.Id,
                RazaoSocial = e.Pessoa.Nome,
                NomeFantasia = e.NomeFantasia ?? "—",
                Cnpj = e.Pessoa.Documento != null
                    ? e.Pessoa.Documento.Numero
                    : "—",
                Tipo = e.EmpresaMatrizId == null ? "Matriz" : "Filial",
                Matriz = e.EmpresaMatriz != null
                    ? e.EmpresaMatriz.Pessoa.Nome
                    : "—",
                Ativa = e.Ativa
            })
            .ToListAsync();
    }

    public sealed class EmpresaListagemItem
    {
        public int Id { get; set; }
        public string RazaoSocial { get; set; } = string.Empty;
        public string NomeFantasia { get; set; } = string.Empty;
        public string Cnpj { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string Matriz { get; set; } = string.Empty;
        public bool Ativa { get; set; }
    }
}