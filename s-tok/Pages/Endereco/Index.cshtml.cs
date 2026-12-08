using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Pages.Shared;

namespace s_tok.Pages.Endereco;

public class IndexModel(S_tokDbContext context) : PageModel
{
    public List<ItemEndereco> Enderecos { get; private set; } = [];
    public PaginacaoModel Paginacao { get; private set; } = new();

    public async Task OnGetAsync(int pagina = 1)
    {
        var consulta = context.Enderecos
            .AsNoTracking()
            .OrderByDescending(e => e.Principal)
            .ThenBy(e => e.Pessoa.Nome)
            .ThenBy(e => e.Id)
            .Select(e => new ItemEndereco
            {
                Id = e.Id,
                Pessoa = e.Pessoa.Nome,
                Logradouro = e.Logradouro + (e.Numero == null ? "" : ", " + e.Numero),
                Bairro = e.Bairro,
                CidadeUf = e.Cidade + "/" + e.Uf,
                Cep = e.Cep ?? "—",
                Principal = e.Principal
            });

        var resultado = await PaginacaoHelper.PaginarAsync(consulta, pagina);

        Enderecos = resultado.Itens.ToList();
        Paginacao = resultado.Paginacao;
    }

    public sealed class ItemEndereco
    {
        public int Id { get; set; }
        public string Pessoa { get; set; } = "";
        public string Logradouro { get; set; } = "";
        public string Bairro { get; set; } = "";
        public string CidadeUf { get; set; } = "";
        public string Cep { get; set; } = "";
        public bool Principal { get; set; }
    }
}