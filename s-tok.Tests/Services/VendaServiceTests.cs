using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using s_tok.Models;
using s_tok.Models.Enums;
using s_tok.Rules.Vendas;
using s_tok.Services;
using s_tok.Services.Autorizacao;
using s_tok.Services.Vendas;

namespace s_tok.Tests.Services;

public sealed class VendaServiceTests
{
    [Fact]
    public async Task FinalizarAsync_VendaComConversaoEPagamentoMisto_DeveGravarTudoNaMesmaOperacao()
    {
        await using var fixture = await VendaServiceFixture.CriarAsync();

        var resultado = await fixture.Servico.FinalizarAsync(
            new FinalizarVendaRequest(
                Guid.NewGuid(),
                [new ItemVendaSolicitado(fixture.ProdutoId, fixture.ProdutoItemId, 2m)],
                [
                    new PagamentoVendaSolicitado(FormaPagamento.Dinheiro, 40m),
                    new PagamentoVendaSolicitado(FormaPagamento.Pix, 50m)
                ]),
            fixture.IdentityUserId);

        Assert.True(resultado.Sucesso);
        Assert.True(resultado.Dados > 0);

        var venda = await fixture.Context.Vendas
            .Include(x => x.Itens)
            .Include(x => x.Pagamentos)
            .SingleAsync();

        Assert.Equal(1, venda.Numero);
        Assert.Equal(StatusVenda.Concluida, venda.Status);
        Assert.Equal(90m, venda.Total);
        Assert.Equal(fixture.CaixaSessaoId, venda.CaixaSessaoId);
        Assert.Equal(5m, venda.Itens.Single().FatorConversaoAplicado);
        Assert.Equal(2m, venda.Itens.Single().Quantidade);
        Assert.Equal(2, venda.Pagamentos.Count);

        var estoque = await fixture.Context.Estoques.SingleAsync();
        Assert.Equal(0m, estoque.Quantidade);

        var movimentoEstoque = await fixture.Context.MovimentacoesEstoque.SingleAsync();
        Assert.Equal(-10m, movimentoEstoque.Quantidade);
        Assert.Equal(TipoMovimentacao.Venda, movimentoEstoque.Tipo);
        Assert.Equal(venda.Id, movimentoEstoque.VendaId);

        var movimentoCaixa = await fixture.Context.MovimentacoesCaixa.SingleAsync();
        Assert.Equal(TipoMovimentacaoCaixa.Venda, movimentoCaixa.Tipo);
        Assert.Equal(40m, movimentoCaixa.Valor);
        Assert.Equal(fixture.CaixaSessaoId, movimentoCaixa.CaixaSessaoId);
    }

    [Fact]
    public async Task FinalizarAsync_EstoqueInsuficiente_DeveRejeitarSemPersistirAlteracoes()
    {
        await using var fixture = await VendaServiceFixture.CriarAsync();

        var resultado = await fixture.Servico.FinalizarAsync(
            new FinalizarVendaRequest(
                Guid.NewGuid(),
                [new ItemVendaSolicitado(fixture.ProdutoId, fixture.ProdutoItemId, 3m)],
                [new PagamentoVendaSolicitado(FormaPagamento.Dinheiro, 135m)]),
            fixture.IdentityUserId);

        Assert.False(resultado.Sucesso);
        Assert.Contains("Estoque insuficiente", resultado.Erro);

        Assert.Empty(await fixture.Context.Vendas.ToListAsync());
        Assert.Empty(await fixture.Context.MovimentacoesEstoque.ToListAsync());
        Assert.Empty(await fixture.Context.MovimentacoesCaixa.ToListAsync());
        Assert.Equal(10m, (await fixture.Context.Estoques.SingleAsync()).Quantidade);
    }

    [Fact]
    public async Task FinalizarAsync_DuasFormasDoMesmoProduto_DeveValidarEstoqueAcumulado()
    {
        await using var fixture = await VendaServiceFixture.CriarAsync();

        var outraForma = new ProdutoItem
        {
            ProdutoId = fixture.ProdutoId,
            Descricao = "Unidade",
            FatorConversao = 1m,
            PrecoVenda = 10m,
            Ativo = true
        };
        fixture.Context.ProdutoItens.Add(outraForma);
        await fixture.Context.SaveChangesAsync();

        var resultado = await fixture.Servico.FinalizarAsync(
            new FinalizarVendaRequest(
                Guid.NewGuid(),
                [
                    new ItemVendaSolicitado(fixture.ProdutoId, fixture.ProdutoItemId, 2m),
                    new ItemVendaSolicitado(fixture.ProdutoId, outraForma.Id, 1m)
                ],
                [new PagamentoVendaSolicitado(FormaPagamento.Dinheiro, 100m)]),
            fixture.IdentityUserId);

        Assert.False(resultado.Sucesso);
        Assert.Contains("Estoque insuficiente", resultado.Erro);
        Assert.Empty(await fixture.Context.Vendas.ToListAsync());
        Assert.Empty(await fixture.Context.MovimentacoesEstoque.ToListAsync());
        Assert.Empty(await fixture.Context.MovimentacoesCaixa.ToListAsync());
        Assert.Equal(10m, (await fixture.Context.Estoques.SingleAsync()).Quantidade);
    }


    [Fact]
    public async Task FinalizarAsync_MesmaChaveESolicitacao_DeveRetornarVendaExistenteSemDuplicarLancamentos()
    {
        await using var fixture = await VendaServiceFixture.CriarAsync();
        var chave = Guid.NewGuid();
        var solicitacao = new FinalizarVendaRequest(
            chave,
            [new ItemVendaSolicitado(fixture.ProdutoId, fixture.ProdutoItemId, 2m)],
            [
                new PagamentoVendaSolicitado(FormaPagamento.Dinheiro, 40m),
                new PagamentoVendaSolicitado(FormaPagamento.Pix, 50m)
            ]);

        var primeira = await fixture.Servico.FinalizarAsync(
            solicitacao, fixture.IdentityUserId);
        var segunda = await fixture.Servico.FinalizarAsync(
            solicitacao, fixture.IdentityUserId);

        Assert.True(primeira.Sucesso);
        Assert.True(segunda.Sucesso);
        Assert.Equal(primeira.Dados, segunda.Dados);
        Assert.Single(await fixture.Context.Vendas.ToListAsync());
        Assert.Single(await fixture.Context.MovimentacoesEstoque.ToListAsync());
        Assert.Single(await fixture.Context.MovimentacoesCaixa.ToListAsync());
        Assert.Equal(0m, (await fixture.Context.Estoques.SingleAsync()).Quantidade);
    }

    [Fact]
    public async Task FinalizarAsync_MesmaChaveComConteudoDiferente_DeveRejeitarSemDuplicarVenda()
    {
        await using var fixture = await VendaServiceFixture.CriarAsync();
        var chave = Guid.NewGuid();

        var primeira = await fixture.Servico.FinalizarAsync(
            new FinalizarVendaRequest(
                chave,
                [new ItemVendaSolicitado(fixture.ProdutoId, fixture.ProdutoItemId, 1m)],
                [new PagamentoVendaSolicitado(FormaPagamento.Dinheiro, 45m)]),
            fixture.IdentityUserId);

        var segunda = await fixture.Servico.FinalizarAsync(
            new FinalizarVendaRequest(
                chave,
                [new ItemVendaSolicitado(fixture.ProdutoId, fixture.ProdutoItemId, 2m)],
                [new PagamentoVendaSolicitado(FormaPagamento.Dinheiro, 90m)]),
            fixture.IdentityUserId);

        Assert.True(primeira.Sucesso);
        Assert.False(segunda.Sucesso);
        Assert.Contains("chave informada já foi utilizada", segunda.Erro);
        Assert.Single(await fixture.Context.Vendas.ToListAsync());
        Assert.Single(await fixture.Context.MovimentacoesEstoque.ToListAsync());
        Assert.Single(await fixture.Context.MovimentacoesCaixa.ToListAsync());
    }

    [Fact]
    public async Task FinalizarAsync_SessaoFechada_DeveRejeitarVenda()
    {
        await using var fixture = await VendaServiceFixture.CriarAsync();
        var sessao = await fixture.Context.CaixaSessoes.SingleAsync();
        sessao.FechadoEm = DateTime.UtcNow;
        await fixture.Context.SaveChangesAsync();

        var resultado = await fixture.Servico.FinalizarAsync(
            new FinalizarVendaRequest(
                Guid.NewGuid(),
                [new ItemVendaSolicitado(fixture.ProdutoId, fixture.ProdutoItemId, 1m)],
                [new PagamentoVendaSolicitado(FormaPagamento.Dinheiro, 45m)]),
            fixture.IdentityUserId);

        Assert.False(resultado.Sucesso);
        Assert.Contains("sessão de caixa aberta", resultado.Erro);
        Assert.Empty(await fixture.Context.Vendas.ToListAsync());
    }
}

internal sealed class VendaServiceFixture : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    private VendaServiceFixture(SqliteConnection connection, S_tokDbContext context)
    {
        _connection = connection;
        Context = context;

        var userStore = new UserStore<IdentityUser, IdentityRole, S_tokDbContext>(context);
        var userManager = new UserManager<IdentityUser>(
            userStore,
            Options.Create(new IdentityOptions()),
            new PasswordHasher<IdentityUser>(),
            Array.Empty<IUserValidator<IdentityUser>>(),
            Array.Empty<IPasswordValidator<IdentityUser>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null,
            NullLogger<UserManager<IdentityUser>>.Instance);

        var consultas = new CaixaConsultaService(context);
        var autorizacao = new CaixaAutorizacaoService(userManager, consultas);

        Servico = new VendaService(
            context,
            autorizacao,
            consultas,
            new RegraFinalizacaoVenda());
    }

    public S_tokDbContext Context { get; }
    public VendaService Servico { get; }
    public int ProdutoId { get; private set; }
    public int ProdutoItemId { get; private set; }
    public int CaixaSessaoId { get; private set; }
    public string IdentityUserId { get; private set; } = string.Empty;

    public static async Task<VendaServiceFixture> CriarAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<S_tokDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new S_tokDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var fixture = new VendaServiceFixture(connection, context);
        await fixture.InicializarAsync();
        return fixture;
    }

    private async Task InicializarAsync()
    {
        var identityUser = new IdentityUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = "operador.teste",
            NormalizedUserName = "OPERADOR.TESTE",
            Email = "operador.teste@example.test",
            NormalizedEmail = "OPERADOR.TESTE@EXAMPLE.TEST",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        var role = new IdentityRole
        {
            Id = Guid.NewGuid().ToString(),
            Name = "Operador",
            NormalizedName = "OPERADOR"
        };

        var loja = new Loja { Nome = "Loja de teste", Ativa = true };
        var pessoa = new Pessoa { Nome = "Operador de teste" };
        var equipe = new Equipe { Pessoa = pessoa, Loja = loja, Ativo = true };
        var usuario = new Usuario
        {
            NomeCompleto = pessoa.Nome,
            IdentityUserId = identityUser.Id,
            IdentityUser = identityUser,
            Pessoa = pessoa
        };

        var sessao = new CaixaSessao
        {
            Loja = loja,
            Equipe = equipe,
            AbertoPorIdentityUserId = identityUser.Id,
            AbertoEm = DateTime.UtcNow,
            ValorAbertura = 100m
        };

        var produto = new Produto
        {
            Codigo = "PROD-001",
            Nome = "Produto de teste",
            UnidadeBase = "UN",
            PrecoCusto = 20m,
            PrecoVenda = 10m,
            Ativo = true
        };

        var produtoItem = new ProdutoItem
        {
            Produto = produto,
            Descricao = "Caixa com 5 unidades",
            FatorConversao = 5m,
            PrecoVenda = 45m,
            Ativo = true
        };

        var estoque = new Estoque
        {
            Produto = produto,
            Loja = loja,
            Quantidade = 10m
        };

        Context.Users.Add(identityUser);
        Context.Roles.Add(role);
        Context.UserRoles.Add(new IdentityUserRole<string>
        {
            UserId = identityUser.Id,
            RoleId = role.Id
        });
        Context.Lojas.Add(loja);
        Context.Pessoas.Add(pessoa);
        Context.Equipe.Add(equipe);
        Context.Usuarios.Add(usuario);
        Context.CaixaSessoes.Add(sessao);
        Context.Produtos.Add(produto);
        Context.ProdutoItens.Add(produtoItem);
        Context.Estoques.Add(estoque);

        await Context.SaveChangesAsync();

        ProdutoId = produto.Id;
        ProdutoItemId = produtoItem.Id;
        CaixaSessaoId = sessao.Id;
        IdentityUserId = identityUser.Id;
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
