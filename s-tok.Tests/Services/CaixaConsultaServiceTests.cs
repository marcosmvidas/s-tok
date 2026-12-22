using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using s_tok.Models;
using s_tok.Services;

namespace s_tok.Tests.Services;

public sealed class CaixaConsultaServiceTests
{
    [Fact]
    public async Task ObterSaldoReferenciaUltimaSessaoAsync_SemHistorico_DeveRetornarZero()
    {
        await using var fixture = await CaixaConsultaFixture.CriarAsync();

        var saldo = await fixture.Consultas.ObterSaldoReferenciaUltimaSessaoAsync(
            fixture.PontoVendaId);

        Assert.Equal(0m, saldo);
    }

    [Fact]
    public async Task ObterSaldoReferenciaUltimaSessaoAsync_DevePriorizarSaldoRemanescente()
    {
        await using var fixture = await CaixaConsultaFixture.CriarAsync();
        await fixture.AdicionarSessaoFechadaAsync(
            fechadoEm: DateTime.UtcNow,
            saldoRemanescente: 55m,
            valorFechamento: 100m,
            saldoEsperado: 95m);

        var saldo = await fixture.Consultas.ObterSaldoReferenciaUltimaSessaoAsync(
            fixture.PontoVendaId);

        Assert.Equal(55m, saldo);
    }

    [Fact]
    public async Task ObterSaldoReferenciaUltimaSessaoAsync_SemSaldoRemanescente_DeveUsarValorFechamento()
    {
        await using var fixture = await CaixaConsultaFixture.CriarAsync();
        await fixture.AdicionarSessaoFechadaAsync(
            fechadoEm: DateTime.UtcNow,
            saldoRemanescente: null,
            valorFechamento: 80m,
            saldoEsperado: 75m);

        var saldo = await fixture.Consultas.ObterSaldoReferenciaUltimaSessaoAsync(
            fixture.PontoVendaId);

        Assert.Equal(80m, saldo);
    }

    [Fact]
    public async Task ObterSaldoReferenciaUltimaSessaoAsync_DeveSelecionarSessaoFechadaMaisRecente()
    {
        await using var fixture = await CaixaConsultaFixture.CriarAsync();
        await fixture.AdicionarSessaoFechadaAsync(
            fechadoEm: DateTime.UtcNow.AddDays(-1),
            saldoRemanescente: 20m,
            valorFechamento: 30m,
            saldoEsperado: 30m);
        await fixture.AdicionarSessaoFechadaAsync(
            fechadoEm: DateTime.UtcNow,
            saldoRemanescente: 45m,
            valorFechamento: 60m,
            saldoEsperado: 60m);
        await fixture.AdicionarSessaoAbertaAsync(valorAbertura: 999m);

        var saldo = await fixture.Consultas.ObterSaldoReferenciaUltimaSessaoAsync(
            fixture.PontoVendaId);

        Assert.Equal(45m, saldo);
    }

    [Fact]
    public async Task ObterOperadorAtivoAsync_DeveRetornarSomenteEquipeAtiva()
    {
        await using var fixture = await CaixaConsultaFixture.CriarAsync();

        var operador = await fixture.Consultas.ObterOperadorAtivoAsync(
            fixture.EquipeId);

        Assert.NotNull(operador);
        Assert.Equal(fixture.EquipeId, operador.Id);
        Assert.Equal(fixture.LojaId, operador.LojaId);
        Assert.Equal(fixture.IdentityUserId, operador.IdentityUserId);

        var inativo = await fixture.Consultas.ObterOperadorAtivoAsync(
            fixture.EquipeInativaId);

        Assert.Null(inativo);
    }

    [Fact]
    public async Task ObterVinculoEquipeAtivoAsync_DeveRetornarVinculoDaPessoa()
    {
        await using var fixture = await CaixaConsultaFixture.CriarAsync();

        var vinculo = await fixture.Consultas.ObterVinculoEquipeAtivoAsync(
            fixture.IdentityUserId);

        Assert.NotNull(vinculo);
        Assert.Equal(fixture.EquipeId, vinculo.EquipeId);
        Assert.Equal(fixture.LojaId, vinculo.LojaId);
    }

    [Fact]
    public async Task ObterVinculoEquipeAtivoAsync_UsuarioSemVinculo_DeveRetornarNulo()
    {
        await using var fixture = await CaixaConsultaFixture.CriarAsync();

        var vinculo = await fixture.Consultas.ObterVinculoEquipeAtivoAsync(
            "identidade-inexistente");

        Assert.Null(vinculo);
    }
}

internal sealed class CaixaConsultaFixture : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    private CaixaConsultaFixture(SqliteConnection connection, S_tokDbContext context)
    {
        _connection = connection;
        Context = context;
        Consultas = new CaixaConsultaService(context);
    }

    public S_tokDbContext Context { get; }
    public CaixaConsultaService Consultas { get; }
    public int LojaId { get; private set; }
    public int PontoVendaId { get; private set; }
    public int EquipeId { get; private set; }
    public int EquipeInativaId { get; private set; }
    public string IdentityUserId { get; private set; } = string.Empty;

    public static async Task<CaixaConsultaFixture> CriarAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<S_tokDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new S_tokDbContext(options);
        await context.Database.EnsureCreatedAsync();

        var fixture = new CaixaConsultaFixture(connection, context);
        await fixture.InicializarAsync();
        return fixture;
    }

    private async Task InicializarAsync()
    {
        var loja = new Loja { Nome = "Loja de teste", Ativa = true };
        var pessoa = new Pessoa { Nome = "Operador de teste" };
        var pessoaInativa = new Pessoa { Nome = "Equipe inativa" };
        var identityUser = new IdentityUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = "operador.teste",
            NormalizedUserName = "OPERADOR.TESTE",
            Email = "operador.teste@example.test",
            NormalizedEmail = "OPERADOR.TESTE@EXAMPLE.TEST",
            SecurityStamp = Guid.NewGuid().ToString()
        };

        var equipe = new Equipe { Pessoa = pessoa, Loja = loja, Ativo = true };
        var equipeInativa = new Equipe
        {
            Pessoa = pessoaInativa,
            Loja = loja,
            Ativo = false
        };

        var usuario = new Usuario
        {
            NomeCompleto = pessoa.Nome,
            IdentityUserId = identityUser.Id,
            IdentityUser = identityUser,
            Pessoa = pessoa
        };

        var pontoVenda = new PontoVenda
        {
            Loja = loja,
            Codigo = "TESTE-01",
            Nome = "PDV de teste",
            Ativo = true
        };

        Context.Users.Add(identityUser);
        Context.Lojas.Add(loja);
        Context.Pessoas.AddRange(pessoa, pessoaInativa);
        Context.Equipe.AddRange(equipe, equipeInativa);
        Context.Usuarios.Add(usuario);
        Context.PontosVenda.Add(pontoVenda);
        await Context.SaveChangesAsync();

        LojaId = loja.Id;
        PontoVendaId = pontoVenda.Id;
        EquipeId = equipe.Id;
        EquipeInativaId = equipeInativa.Id;
        IdentityUserId = identityUser.Id;
    }

    public async Task AdicionarSessaoFechadaAsync(
        DateTime fechadoEm,
        decimal? saldoRemanescente,
        decimal? valorFechamento,
        decimal? saldoEsperado)
    {
        var sessao = CriarSessao();
        sessao.FechadoEm = fechadoEm;
        sessao.SaldoRemanescenteGaveta = saldoRemanescente;
        sessao.ValorFechamento = valorFechamento;
        sessao.SaldoEsperadoFechamento = saldoEsperado;

        Context.CaixaSessoes.Add(sessao);
        await Context.SaveChangesAsync();
    }

    public async Task AdicionarSessaoAbertaAsync(decimal valorAbertura)
    {
        var sessao = CriarSessao();
        sessao.ValorAbertura = valorAbertura;

        Context.CaixaSessoes.Add(sessao);
        await Context.SaveChangesAsync();
    }

    private CaixaSessao CriarSessao() =>
        new()
        {
            LojaId = LojaId,
            EquipeId = EquipeId,
            PontoVendaId = PontoVendaId,
            AbertoEm = DateTime.UtcNow,
            AbertoPorIdentityUserId = IdentityUserId
        };

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
