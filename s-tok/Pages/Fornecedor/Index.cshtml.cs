using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Pages.Shared;

namespace s_tok.Pages.Fornecedor
{
    public class IndexModel : PageModel
    {
        private readonly S_tokDbContext _context;

        public IndexModel(S_tokDbContext context)
        {
            _context = context;
        }

        public List<FornecedorListagemItem> Fornecedores { get; private set; } = [];
        public PaginacaoModel Paginacao { get; private set; } = new();

        public async Task OnGetAsync(int pagina = 1)
        {
            var consulta = _context.Fornecedores
                .AsNoTracking()
                .Where(f => f.Ativo)
                .OrderBy(f => f.Pessoa.Nome)
                .ThenBy(f => f.Id)
                .Select(f => new FornecedorListagemItem
                {
                    Id = f.Id,
                    Nome = f.Pessoa.Nome,
                    Documento = f.Pessoa.Documento != null
                        ? f.Pessoa.Documento.Numero
                        : "—",
                    Contato = f.Pessoa.Contatos
                        .OrderBy(x => x.Tipo)
                        .Select(x => x.Valor)
                        .FirstOrDefault() ?? "—",
                    Ativo = f.Ativo
                });

            var resultado = await PaginacaoHelper.PaginarAsync(consulta, pagina);

            Fornecedores = resultado.Itens.ToList();
            Paginacao = resultado.Paginacao;
        }

        public sealed class FornecedorListagemItem
        {
            public int Id { get; set; }
            public string Nome { get; set; } = string.Empty;
            public string Documento { get; set; } = string.Empty;
            public string Contato { get; set; } = string.Empty;
            public bool Ativo { get; set; }
        }
    }
}