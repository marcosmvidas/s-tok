using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Pages.Shared;
using s_tok.Services;

namespace s_tok.Pages.Equipe;

[Authorize(Roles = "SuperAdmin,Admin")]
public class RegistroModel(
    UserManager<IdentityUser> userManager,
    RoleManager<IdentityRole> roleManager,
    S_tokDbContext context) : PageModel
{
    [BindProperty]
    public EntradaRegistro Entrada { get; set; } = new();

    public List<LojaOpcao> LojasDisponiveis { get; private set; } = [];
    public List<string> PerfisDisponiveis { get; private set; } = [];

    public DadosComplementaresPessoaModel? DadosComplementares { get; private set; }

    public bool AcessoConfigurado { get; private set; }
    public string? EmailAcesso { get; private set; }
    public string? PerfilAcesso { get; private set; }
    public int? LojaEquipeId { get; private set; }

    private void CarregarPerfis()
    {
        PerfisDisponiveis = User.IsInRole("SuperAdmin")
            ? ["Admin", "Operador"]
            : ["Operador"];
    }

    private async Task CarregarLojasAsync()
    {
        LojasDisponiveis = await context.Lojas
            .AsNoTracking()
            .Where(loja => loja.Ativa)
            .OrderBy(loja => loja.Nome)
            .Select(loja => new LojaOpcao
            {
                Id = loja.Id,
                Nome = loja.Nome
            })
            .ToListAsync();
    }

    public async Task<IActionResult> OnGetAsync(int? pessoaId)
    {
        await CarregarLojasAsync();
        CarregarPerfis();

        if (!pessoaId.HasValue)
            return Page();

        var pessoa = await context.Pessoas
            .AsNoTracking()
            .Where(p => p.Id == pessoaId.Value &&
                        context.Equipe.Any(e => e.PessoaId == p.Id))
            .Select(p => new
            {
                p.Id,
                p.Nome,
                LojaId = context.Equipe
                    .Where(e => e.PessoaId == p.Id && e.Ativo)
                    .Select(e => e.LojaId)
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync();

        if (pessoa is null)
            return NotFound();

        DadosComplementares = await MontarDadosComplementaresAsync(
            pessoa.Id,
            pessoa.Nome,
            "/Equipe/Index");

        LojaEquipeId = pessoa.LojaId;

        await CarregarAcessoAsync(pessoa.Id);

        return Page();
    }

    private async Task<DadosComplementaresPessoaModel> MontarDadosComplementaresAsync(
        int pessoaId, string nome, string paginaConcluir)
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
            PaginaConcluir = paginaConcluir,
            Documento = documento,
            PossuiDocumento = documento is not null,
            Contatos = contatos,
            Enderecos = enderecos
        };
    }

    private async Task CarregarAcessoAsync(int pessoaId)
    {
        var identityUserId = await context.Usuarios
            .AsNoTracking()
            .Where(u => u.PessoaId == pessoaId)
            .Select(u => u.IdentityUserId)
            .FirstOrDefaultAsync();

        if (string.IsNullOrWhiteSpace(identityUserId))
            return;

        var usuario = await userManager.FindByIdAsync(identityUserId);

        if (usuario is null)
            return;

        AcessoConfigurado = true;
        EmailAcesso = usuario.Email;

        var perfis = await userManager.GetRolesAsync(usuario);
        PerfilAcesso = perfis.Count > 0
            ? string.Join(", ", perfis)
            : "Sem perfil";
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await CarregarLojasAsync();

        if (!ModelState.IsValid)
            return Page();

        var lojaValida = await context.Lojas
            .AnyAsync(loja =>
                loja.Id == Entrada.LojaId &&
                loja.Ativa);

        if (!lojaValida)
        {
            ModelState.AddModelError(
                "Entrada.LojaId",
                "Selecione uma loja ativa.");
            return Page();
        }

        var nome = Entrada.NomeCompleto.Trim();

        await using var transacao =
            await context.Database.BeginTransactionAsync();

        try
        {
            var pessoa = new s_tok.Models.Pessoa
            {
                Nome = nome,
                CriadoEm = DateTime.UtcNow
            };

            context.Pessoas.Add(pessoa);

            context.Equipe.Add(new s_tok.Models.Equipe
            {
                Pessoa = pessoa,
                LojaId = Entrada.LojaId,
                Ativo = true
            });

            await context.SaveChangesAsync();
            await transacao.CommitAsync();

            TempData["Sucesso"] =
                "Membro da equipe cadastrado. Agora você pode incluir os dados complementares e configurar o acesso.";

            return RedirectToPage(
                "/Equipe/Registro",
                new { pessoaId = pessoa.Id });
        }
        catch (DbUpdateException ex)
        {
            await transacao.RollbackAsync();

            ModelState.AddModelError(
                string.Empty,
                "Não foi possível salvar o cadastro. Verifique os dados e tente novamente.");

            return Page();
        }
    }

    public async Task<IActionResult> OnPostAcessoAsync(
        [FromForm] AcessoInput input)
    {
        CarregarPerfis();

        ModelState.Clear();

        if (!TryValidateModel(input))
            return ErrosValidacao();

        if (!PerfisDisponiveis.Contains(input.Perfil))
        {
            ModelState.AddModelError(
                nameof(input.Perfil),
                "Você não tem permissão para atribuir esse perfil.");

            return ErrosValidacao();
        }

        var equipe = await context.Equipe
            .Include(e => e.Pessoa)
            .FirstOrDefaultAsync(e =>
                e.PessoaId == input.PessoaId &&
                e.Ativo);

        if (equipe is null)
        {
            ModelState.AddModelError(
                nameof(input.PessoaId),
                "O membro da equipe não foi encontrado ou está inativo.");

            return ErrosValidacao();
        }

        var lojaValida = await context.Lojas
            .AnyAsync(loja =>
                loja.Id == input.LojaId &&
                loja.Ativa);

        if (!lojaValida)
        {
            ModelState.AddModelError(
                nameof(input.LojaId),
                "Selecione uma loja ativa.");

            return ErrosValidacao();
        }

        var acessoExistente = await context.Usuarios
            .AnyAsync(u => u.PessoaId == input.PessoaId);

        if (acessoExistente)
        {
            ModelState.AddModelError(
                string.Empty,
                "Esta pessoa já possui um acesso cadastrado.");

            return ErrosValidacao();
        }

        input.Email = input.Email.Trim();
        input.Username = input.Username.Trim();

        if (await userManager.FindByEmailAsync(input.Email) is not null)
        {
            ModelState.AddModelError(
                nameof(input.Email),
                "Este e-mail já está em uso.");

            return ErrosValidacao();
        }

        if (await userManager.FindByNameAsync(input.Username) is not null)
        {
            ModelState.AddModelError(
                nameof(input.Username),
                "Este nome de usuário já está em uso.");

            return ErrosValidacao();
        }

        if (!await roleManager.RoleExistsAsync(input.Perfil))
        {
            ModelState.AddModelError(
                nameof(input.Perfil),
                "O perfil selecionado não está cadastrado no sistema.");

            return ErrosValidacao();
        }

        await using var transacao =
            await context.Database.BeginTransactionAsync();

        try
        {
            var identityUser = new IdentityUser
            {
                UserName = input.Username,
                Email = input.Email,
                EmailConfirmed = false
            };

            var resultadoCriacao = await userManager.CreateAsync(
                identityUser,
                input.Senha);

            if (!resultadoCriacao.Succeeded)
            {
                await transacao.RollbackAsync();

                foreach (var erro in resultadoCriacao.Errors)
                    ModelState.AddModelError(string.Empty, erro.Description);

                return ErrosValidacao();
            }

            var resultadoPerfil = await userManager.AddToRoleAsync(
                identityUser,
                input.Perfil);

            if (!resultadoPerfil.Succeeded)
            {
                await transacao.RollbackAsync();

                foreach (var erro in resultadoPerfil.Errors)
                    ModelState.AddModelError(string.Empty, erro.Description);

                return ErrosValidacao();
            }

            equipe.LojaId = input.LojaId;

            context.Usuarios.Add(new Usuario
            {
                NomeCompleto = equipe.Pessoa.Nome,
                IdentityUserId = identityUser.Id,
                PessoaId = equipe.PessoaId
            });

            await context.SaveChangesAsync();
            await transacao.CommitAsync();

            return new JsonResult(new
            {
                sucesso = true,
                mensagem = "Acesso cadastrado com sucesso."
            });
        }
        catch (DbUpdateException)
        {
            await transacao.RollbackAsync();

            return StatusCode(500, new
            {
                sucesso = false,
                mensagem = "Não foi possível salvar o acesso. Verifique se os dados já estão cadastrados."
            });
        }
    }

    private IActionResult ErrosValidacao()
    {
        return BadRequest(new
        {
            sucesso = false,
            erros = ModelState
                .Where(x => x.Value?.Errors.Count > 0)
                .SelectMany(x => x.Value!.Errors.Select(e =>
                    string.IsNullOrWhiteSpace(e.ErrorMessage)
                        ? "Confira os dados informados."
                        : e.ErrorMessage))
                .Distinct()
                .ToArray()
        });
    }

    public sealed class EntradaRegistro
    {
        [Required(ErrorMessage = "Informe o nome do usuário.")]
        [StringLength(150)]
        [Display(Name = "Nome do usuário")]
        public string NomeCompleto { get; set; } = string.Empty;

        [Range(1, int.MaxValue,
            ErrorMessage = "Selecione a loja de atuação.")]
        [Display(Name = "Loja de atuação")]
        public int LojaId { get; set; }
    }

    public sealed class AcessoInput
    {
        [Range(1, int.MaxValue)]
        public int PessoaId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Selecione a loja de atuação.")]
        public int LojaId { get; set; }

        [Required(ErrorMessage = "Informe o e-mail.")]
        [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe o nome de usuário.")]
        [StringLength(50, MinimumLength = 3)]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Informe a senha.")]
        [StringLength(
            100,
            MinimumLength = PasswordPolicy.MinimoSenhaInterna,
            ErrorMessage = "A senha deve ter entre {2} e {1} caracteres.")]
        [DataType(DataType.Password)]
        public string Senha { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirme a senha.")]
        [Compare(nameof(Senha),
            ErrorMessage = "As senhas não coincidem.")]
        [DataType(DataType.Password)]
        public string ConfirmarSenha { get; set; } = string.Empty;

        [Required(ErrorMessage = "Selecione um perfil.")]
        public string Perfil { get; set; } = string.Empty;
    }

    public sealed class LojaOpcao
    {
        public int Id { get; set; }
        public string Nome { get; set; } = string.Empty;
    }
}