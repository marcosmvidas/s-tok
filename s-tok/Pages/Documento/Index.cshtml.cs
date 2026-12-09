using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Pages.Shared;

namespace s_tok.Pages.Documento;

public class IndexModel(S_tokDbContext context) : PageModel
{
    public List<ItemDocumento> Documentos { get; private set; } = [];
    public PaginacaoModel Paginacao { get; private set; } = new();

    public async Task OnGetAsync(int pagina = 1)
    {
        var consulta = context.Documentos
            .AsNoTracking()
            .OrderBy(d => d.Pessoa.Nome)
            .ThenBy(d => d.Id)
            .Select(d => new ItemDocumento
            {
                Id = d.Id,
                Pessoa = d.Pessoa.Nome,
                Tipo = d.Tipo == s_tok.Models.Enums.TipoDocumento.Cpf ? "CPF"
                    : d.Tipo == s_tok.Models.Enums.TipoDocumento.Cnpj ? "CNPJ"
                    : d.Tipo == s_tok.Models.Enums.TipoDocumento.Rg ? "RG" : "CNH",
                Numero = d.Numero
            });

        var resultado = await PaginacaoHelper.PaginarAsync(consulta, pagina);

        Documentos = resultado.Itens.ToList();
        Paginacao = resultado.Paginacao;
    }

    public sealed class ItemDocumento
    {
        public int Id { get; set; }
        public string Pessoa { get; set; } = "";
        public string Tipo { get; set; } = "";
        public string Numero { get; set; } = "";
    }
}