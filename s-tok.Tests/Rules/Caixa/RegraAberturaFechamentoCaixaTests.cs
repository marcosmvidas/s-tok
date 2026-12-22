using s_tok.Models;
using s_tok.Rules.Caixa;

namespace s_tok.Tests.Rules.Caixa;

public sealed class RegraAberturaFechamentoCaixaTests
{
    private readonly RegraAberturaFechamentoCaixa _regra = new();

    [Fact]
    public void ValidarAbertura_DeveAprovarValorNaoNegativoComDuasCasas()
    {
        var resultado = _regra.ValidarAbertura(150.50m);

        Assert.True(resultado.Permitido);
    }

    [Fact]
    public void ValidarAbertura_DeveRejeitarValorNegativo()
    {
        var resultado = _regra.ValidarAbertura(-1m);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void ValidarAbertura_DeveRejeitarMaisDeDuasCasas()
    {
        var resultado = _regra.ValidarAbertura(10.123m);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void ValidarFechamento_DeveExigirJustificativaQuandoHouverDiferenca()
    {
        var resultado = _regra.ValidarFechamento(
            new CaixaSessao(),
            valorContado: 90m,
            motivoFechamento: null,
            saldoEsperado: 100m);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void ValidarFechamento_DeveAprovarDiferencaJustificada()
    {
        var resultado = _regra.ValidarFechamento(
            new CaixaSessao(),
            valorContado: 90m,
            motivoFechamento: "Diferença conferida pelo gestor",
            saldoEsperado: 100m);

        Assert.True(resultado.Permitido);
    }

    [Fact]
    public void ValidarFechamento_DeveRejeitarSessaoJaFechada()
    {
        var sessao = new CaixaSessao
        {
            FechadoEm = DateTime.UtcNow
        };

        var resultado = _regra.ValidarFechamento(
            sessao,
            valorContado: 100m,
            motivoFechamento: null,
            saldoEsperado: 100m);

        Assert.False(resultado.Permitido);
    }
}
