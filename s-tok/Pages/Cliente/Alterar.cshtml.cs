using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Pages.Shared;

namespace s_tok.Pages.Cliente;

public class AlterarModel(S_tokDbContext context) : PageModel
{
    [BindProperty]
    public AlterarInput Input { get; set; } = new();

    public DadosComplementaresPessoaModel DadosComplementares { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var cliente = await context.Clientes.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.PessoaId,
                Nome = c.Pessoa.Nome,
                c.Ativo,
                c.Observacao
            })
            .FirstOrDefaultAsync();

        if (cliente is null)
            return NotFound();

        Input = new AlterarInput
        {
            Id = cliente.Id,
            Ativo = cliente.Ativo,
            Observacao = cliente.Observacao
        };

        DadosComplementares = await MontarDadosComplementaresAsync(
            cliente.PessoaId, cliente.Nome);

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (id != Input.Id)
            return BadRequest();

        Input.Observacao = string.IsNullOrWhiteSpace(Input.Observacao)
            ? null
            : Input.Observacao.Trim();

        if (!ModelState.IsValid)
        {
            await CarregarDadosComplementaresAsync(id);
            return Page();
        }

        var cliente = await context.Clientes
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cliente is null)
            return NotFound();

        cliente.Ativo = Input.Ativo;
        cliente.Observacao = Input.Observacao;

        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(string.Empty,
                "Não foi possível atualizar o cliente. Verifique os dados e tente novamente.");
            await CarregarDadosComplementaresAsync(id);
            return Page();
        }

        TempData["Sucesso"] = "Cliente atualizado com sucesso.";
        return RedirectToPage("/Cliente/Index");
    }

    private async Task CarregarDadosComplementaresAsync(int clienteId)
    {
        var pessoa = await context.Clientes.AsNoTracking()
            .Where(c => c.Id == clienteId)
            .Select(c => new { c.PessoaId, Nome = c.Pessoa.Nome })
            .FirstOrDefaultAsync();

        if (pessoa is not null)
            DadosComplementares = await MontarDadosComplementaresAsync(pessoa.PessoaId, pessoa.Nome);
    }

    private async Task<DadosComplementaresPessoaModel> MontarDadosComplementaresAsync(
        int pessoaId, string nome)
    {
        var documento = await context.Documentos.AsNoTracking()
            .Where(d => d.PessoaId == pessoaId)
            .Select(d => new DocumentoPessoaItem
            {
                Id = d.Id,
                Tipo = (int)d.Tipo,
                TipoDescricao = d.Tipo.ToString(),
                Numero = d.Numero
            })
            .FirstOrDefaultAsync();

        var contatos = await context.Contatos.AsNoTracking()
            .Where(c => c.PessoaId == pessoaId)
            .OrderBy(c => c.Tipo).ThenBy(c => c.Id)
            .Select(c => new ContatoPessoaItem
            {
                Id = c.Id,
                Tipo = (int)c.Tipo,
                TipoDescricao = c.Tipo.ToString(),
                Valor = c.Valor,
                Observacao = c.Observacao
            })
            .ToListAsync();

        var enderecos = await context.Enderecos.AsNoTracking()
            .Where(e => e.PessoaId == pessoaId)
            .OrderByDescending(e => e.Principal).ThenBy(e => e.Id)
            .Select(e => new EnderecoPessoaItem
            {
                Id = e.Id,
                Logradouro = e.Logradouro,
                Numero = e.Numero,
                Complemento = e.Complemento,
                Bairro = e.Bairro,
                Cidade = e.Cidade,
                Uf = e.Uf,
                Cep = e.Cep,
                Principal = e.Principal
            })
            .ToListAsync();

        return new DadosComplementaresPessoaModel
        {
            PessoaId = pessoaId,
            NomePessoa = nome,
            PaginaConcluir = "/Cliente/Index",
            Documento = documento,
            PossuiDocumento = documento is not null,
            Contatos = contatos,
            Enderecos = enderecos
        };
    }

    public sealed class AlterarInput
    {
        public int Id { get; set; }

        [Display(Name = "Cliente ativo")]
        public bool Ativo { get; set; }

        [StringLength(250, ErrorMessage = "As observações devem ter no máximo 250 caracteres.")]
        [Display(Name = "Observações")]
        public string? Observacao { get; set; }
    }
}
