using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Pages.Shared;

namespace s_tok.Pages.Empresa;

public class IndexModel(S_tokDbContext context) : PageModel
{
    public List<EmpresaListagemItem> Empresas { get; private set; } = [];
    public PaginacaoModel Paginacao { get; private set; } = new();

    public async Task OnGetAsync(int pagina = 1)
    {
        var consulta = context.Empresas
            .AsNoTracking()
            .OrderBy(e => e.Pessoa.Nome)
            .ThenBy(e => e.Id)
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
            });

        var resultado = await PaginacaoHelper.PaginarAsync(consulta, pagina);

        Empresas = resultado.Itens.ToList();
        Paginacao = resultado.Paginacao;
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