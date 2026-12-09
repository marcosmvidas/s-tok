using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Pages.Shared;

namespace s_tok.Pages.Loja;

public class IndexModel(S_tokDbContext context) : PageModel
{
    public List<LojaListagemItem> Lojas { get; private set; } = [];
    public PaginacaoModel Paginacao { get; private set; } = new();

    public async Task OnGetAsync(int pagina = 1)
    {
        var consulta = context.Lojas
            .AsNoTracking()
            .OrderBy(l => l.Nome)
            .Select(l => new LojaListagemItem
            {
                Id = l.Id,
                Nome = l.Nome,
                Empresa = l.Empresa != null
                    ? l.Empresa.Pessoa.Nome
                    : "Empresa não vinculada",
                Ativa = l.Ativa
            });

        var resultado = await PaginacaoHelper.PaginarAsync(consulta, pagina);

        Lojas = resultado.Itens.ToList();
        Paginacao = resultado.Paginacao;
    }

    public sealed class LojaListagemItem
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Empresa { get; set; } = string.Empty;
        public bool Ativa { get; set; }
    }
}