using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Pages.Shared;

namespace s_tok.Pages.Cliente
{
    public class IndexModel : PageModel
    {
        private readonly S_tokDbContext _context;

        public IndexModel(S_tokDbContext context)
        {
            _context = context;
        }

        public List<ClienteListagemItem> Clientes { get; private set; } = [];
        public PaginacaoModel Paginacao { get; private set; } = new();

        public async Task OnGetAsync(int pagina = 1)
        {
            var consulta = _context.Clientes
                .AsNoTracking()
                .OrderBy(c => c.Pessoa.Nome)
                .ThenBy(c => c.Id)
                .Select(c => new ClienteListagemItem
                {
                    Id = c.Id,
                    Nome = c.Pessoa.Nome,
                    Documento = c.Pessoa.Documento != null
                        ? c.Pessoa.Documento.Numero
                        : "—",
                    Contato = c.Pessoa.Contatos
                        .OrderBy(x => x.Tipo)
                        .Select(x => x.Valor)
                        .FirstOrDefault() ?? "—",
                    Ativo = c.Ativo
                });

            var resultado = await PaginacaoHelper.PaginarAsync(consulta, pagina);

            Clientes = resultado.Itens.ToList();
            Paginacao = resultado.Paginacao;
        }

        public sealed class ClienteListagemItem
        {
            public int Id { get; set; }
            public string Nome { get; set; } = string.Empty;
            public string Documento { get; set; } = string.Empty;
            public string Contato { get; set; } = string.Empty;
            public bool Ativo { get; set; }
        }
    }
}