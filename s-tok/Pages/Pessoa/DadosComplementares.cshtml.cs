using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Models.Enums;

namespace s_tok.Pages.Pessoa;

public class DadosComplementaresModel(S_tokDbContext context) : PageModel
{
    public async Task<IActionResult> OnPostDocumentoAsync([FromForm] DocumentoInput input)
    {
        if (!TryValidateModel(input))
            return ErrosValidacao();

        if (!Enum.IsDefined(typeof(TipoDocumento), input.Tipo))
            ModelState.AddModelError(nameof(input.Tipo), "Selecione um tipo de documento válido.");

        var numero = input.Tipo is TipoDocumento.Cpf or TipoDocumento.Cnpj
            ? new string((input.Numero ?? string.Empty).Where(char.IsDigit).ToArray())
            : ApenasLetrasENumeros(input.Numero).ToUpperInvariant();

        if (input.Tipo == TipoDocumento.Cpf && numero.Length != 11)
            ModelState.AddModelError(nameof(input.Numero), "O CPF deve conter 11 dígitos.");
        if (input.Tipo == TipoDocumento.Cnpj && numero.Length != 14)
            ModelState.AddModelError(nameof(input.Numero), "O CNPJ deve conter 14 dígitos.");

        var pessoaExiste = await context.Pessoas.AnyAsync(p => p.Id == input.PessoaId);
        if (!pessoaExiste)
            ModelState.AddModelError(nameof(input.PessoaId), "A pessoa informada não foi encontrada.");

        var documento = input.Id > 0
            ? await context.Documentos.FirstOrDefaultAsync(d => d.Id == input.Id && d.PessoaId == input.PessoaId)
            : null;

        if (input.Id > 0 && documento is null)
            ModelState.AddModelError(nameof(input.Id), "O documento não foi encontrado para esta pessoa.");

        if (input.Id == 0 && await context.Documentos.AnyAsync(d => d.PessoaId == input.PessoaId))
            ModelState.AddModelError(nameof(input.PessoaId), "Esta pessoa já possui um documento cadastrado.");

        if (await context.Documentos.AnyAsync(d =>
                d.Numero == numero && d.Id != input.Id))
            ModelState.AddModelError(nameof(input.Numero), "Este número de documento já está vinculado a outra pessoa.");

        if (!ModelState.IsValid)
            return ErrosValidacao();

        if (documento is null)
        {
            documento = new s_tok.Models.Documento { PessoaId = input.PessoaId };
            context.Documentos.Add(documento);
        }

        documento.Tipo = input.Tipo;
        documento.Numero = numero;

        return await SalvarAsync(input.Id > 0
            ? "Documento atualizado com sucesso."
            : "Documento cadastrado com sucesso.");
    }

    public async Task<IActionResult> OnPostContatoAsync([FromForm] ContatoInput input)
    {
        if (!TryValidateModel(input))
            return ErrosValidacao();

        if (!Enum.IsDefined(typeof(TipoContato), input.Tipo))
            ModelState.AddModelError(nameof(input.Tipo), "Selecione um tipo de contato válido.");

        input.Valor = input.Valor.Trim();
        input.Observacao = TextoOuNull(input.Observacao);

        if (input.Tipo == TipoContato.Email &&
            !new EmailAddressAttribute().IsValid(input.Valor))
            ModelState.AddModelError(nameof(input.Valor), "Informe um endereço de e-mail válido.");

        if (!await context.Pessoas.AnyAsync(p => p.Id == input.PessoaId))
            ModelState.AddModelError(nameof(input.PessoaId), "A pessoa informada não foi encontrada.");

        var contato = input.Id > 0
            ? await context.Contatos.FirstOrDefaultAsync(c => c.Id == input.Id && c.PessoaId == input.PessoaId)
            : null;

        if (input.Id > 0 && contato is null)
            ModelState.AddModelError(nameof(input.Id), "O contato não foi encontrado para esta pessoa.");

        if (!ModelState.IsValid)
            return ErrosValidacao();

        if (contato is null)
        {
            contato = new s_tok.Models.Contato { PessoaId = input.PessoaId };
            context.Contatos.Add(contato);
        }

        contato.Tipo = input.Tipo;
        contato.Valor = input.Valor;
        contato.Observacao = input.Observacao;

        return await SalvarAsync(input.Id > 0
            ? "Contato atualizado com sucesso."
            : "Contato cadastrado com sucesso.");
    }

    public async Task<IActionResult> OnPostEnderecoAsync([FromForm] EnderecoInput input)
    {
        if (!TryValidateModel(input))
            return ErrosValidacao();

        input.Logradouro = input.Logradouro.Trim();
        input.Bairro = input.Bairro.Trim();
        input.Cidade = input.Cidade.Trim();
        input.Uf = input.Uf.Trim().ToUpperInvariant();
        input.Cep = NormalizarCep(input.Cep);

        if (!await context.Pessoas.AnyAsync(p => p.Id == input.PessoaId))
            ModelState.AddModelError(nameof(input.PessoaId), "A pessoa informada não foi encontrada.");

        var endereco = input.Id > 0
            ? await context.Enderecos.FirstOrDefaultAsync(e => e.Id == input.Id && e.PessoaId == input.PessoaId)
            : null;

        if (input.Id > 0 && endereco is null)
            ModelState.AddModelError(nameof(input.Id), "O endereço não foi encontrado para esta pessoa.");

        if (!ModelState.IsValid)
            return ErrosValidacao();

        await using var transacao = await context.Database.BeginTransactionAsync();

        if (input.Principal)
        {
            var anteriores = await context.Enderecos
                .Where(e => e.PessoaId == input.PessoaId && e.Principal && e.Id != input.Id)
                .ToListAsync();
            anteriores.ForEach(e => e.Principal = false);
        }

        if (endereco is null)
        {
            endereco = new s_tok.Models.Endereco { PessoaId = input.PessoaId };
            context.Enderecos.Add(endereco);
        }

        endereco.Logradouro = input.Logradouro;
        endereco.Numero = TextoOuNull(input.Numero);
        endereco.Complemento = TextoOuNull(input.Complemento);
        endereco.Bairro = input.Bairro;
        endereco.Cidade = input.Cidade;
        endereco.Uf = input.Uf;
        endereco.Cep = input.Cep;
        endereco.Principal = input.Principal;

        try
        {
            await context.SaveChangesAsync();
            await transacao.CommitAsync();
            var mensagem = input.Id > 0
                ? "Endereço atualizado com sucesso."
                : "Endereço cadastrado com sucesso.";
            TempData["Sucesso"] = mensagem;
            return new JsonResult(new { sucesso = true, mensagem });
        }
        catch (DbUpdateException)
        {
            await transacao.RollbackAsync();
            return new ObjectResult(new { sucesso = false, mensagem = "Não foi possível salvar o endereço. Confira os dados e tente novamente." }) { StatusCode = 500 };
        }
    }

    private async Task<IActionResult> SalvarAsync(string mensagem)
    {
        try
        {
            await context.SaveChangesAsync();
            TempData["Sucesso"] = mensagem;
            return new JsonResult(new { sucesso = true, mensagem });
        }
        catch (DbUpdateException)
        {
            return new ObjectResult(new { sucesso = false, mensagem = "Não foi possível salvar. Verifique se os dados já estão cadastrados." }) { StatusCode = 500 };
        }
    }

    private IActionResult ErrosValidacao() =>
        BadRequest(new
        {
            sucesso = false,
            erros = ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .SelectMany(x => x.Value!.Errors.Select(e =>
                    string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Confira os dados informados." : e.ErrorMessage))
                .Distinct()
                .ToArray()
        });

    private static string ApenasLetrasENumeros(string? valor) =>
        new((valor ?? string.Empty).Where(char.IsLetterOrDigit).ToArray());

    private static string? NormalizarCep(string? valor)
    {
        var digitos = new string((valor ?? string.Empty).Where(char.IsDigit).ToArray());
        return digitos.Length == 8 ? digitos : TextoOuNull(valor);
    }

    private static string? TextoOuNull(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    public sealed class DocumentoInput
    {
        public int Id { get; set; }
        [Range(1, int.MaxValue)]
        public int PessoaId { get; set; }
        public TipoDocumento Tipo { get; set; } = TipoDocumento.Cpf;
        [Required, StringLength(20)]
        public string Numero { get; set; } = string.Empty;
    }

    public sealed class ContatoInput
    {
        public int Id { get; set; }
        [Range(1, int.MaxValue)]
        public int PessoaId { get; set; }
        public TipoContato Tipo { get; set; } = TipoContato.Telefone;
        [Required, StringLength(150)]
        public string Valor { get; set; } = string.Empty;
        [StringLength(250)]
        public string? Observacao { get; set; }
    }

    public sealed class EnderecoInput
    {
        public int Id { get; set; }
        [Range(1, int.MaxValue)]
        public int PessoaId { get; set; }
        [Required, StringLength(150)]
        public string Logradouro { get; set; } = string.Empty;
        [StringLength(30)]
        public string? Numero { get; set; }
        [StringLength(100)]
        public string? Complemento { get; set; }
        [Required, StringLength(80)]
        public string Bairro { get; set; } = string.Empty;
        [Required, StringLength(80)]
        public string Cidade { get; set; } = string.Empty;
        [Required, StringLength(2, MinimumLength = 2)]
        public string Uf { get; set; } = string.Empty;
        [StringLength(9)]
        public string? Cep { get; set; }
        public bool Principal { get; set; }
    }
}
