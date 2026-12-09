using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Pages.Shared;

namespace s_tok.Pages.Contato;

public class IndexModel(S_tokDbContext context) : PageModel
{
    public List<ItemContato> Contatos { get; private set; } = [];
    public PaginacaoModel Paginacao { get; private set; } = new();

    public async Task OnGetAsync(int pagina = 1)
    {
        var consulta = context.Contatos
            .AsNoTracking()
            .OrderBy(c => c.Pessoa.Nome)
            .ThenBy(c => c.Tipo)
            .ThenBy(c => c.Id)
            .Select(c => new ItemContato
            {
                Id = c.Id,
                Pessoa = c.Pessoa.Nome,
                Tipo = c.Tipo == s_tok.Models.Enums.TipoContato.Telefone ? "Telefone"
                    : c.Tipo == s_tok.Models.Enums.TipoContato.WhatsApp ? "WhatsApp"
                    : c.Tipo == s_tok.Models.Enums.TipoContato.Email ? "e-mail" : "Outro",
                Valor = c.Valor,
                Observacao = c.Observacao ?? "—"
            });

        var resultado = await PaginacaoHelper.PaginarAsync(consulta, pagina);

        Contatos = resultado.Itens.ToList();
        Paginacao = resultado.Paginacao;
    }

    public sealed class ItemContato
    {
        public int Id { get; set; }
        public string Pessoa { get; set; } = "";
        public string Tipo { get; set; } = "";
        public string Valor { get; set; } = "";
        public string Observacao { get; set; } = "";
    }
}