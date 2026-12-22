using s_tok.Models;
using s_tok.Models.Enums;
using s_tok.Rules.Caixa;

namespace s_tok.Tests.Rules.Caixa;

public sealed class CalculadoraSaldoCaixaTests
{
    [Fact]
    public void Calcular_DeveConsiderarEntradasESaidasDaGaveta()
    {
        var sessao = new CaixaSessao
        {
            ValorAbertura = 200m,
            Movimentacoes =
            [
                CriarMovimentacao(TipoMovimentacaoCaixa.Suprimento, 50m),
                CriarMovimentacao(TipoMovimentacaoCaixa.Venda, 80m),
                CriarMovimentacao(TipoMovimentacaoCaixa.AjusteEntrada, 10m),
                CriarMovimentacao(TipoMovimentacaoCaixa.Sangria, 30m),
                CriarMovimentacao(TipoMovimentacaoCaixa.Devolucao, 20m),
                CriarMovimentacao(TipoMovimentacaoCaixa.RetiradaFechamento, 15m),
                CriarMovimentacao(TipoMovimentacaoCaixa.AjusteSaida, 5m)
            ]
        };

        var saldo = CalculadoraSaldoCaixa.Calcular(sessao);

        Assert.Equal(270m, saldo);
    }

    [Fact]
    public void Calcular_DeveArredondarResultadoParaDuasCasas()
    {
        var sessao = new CaixaSessao
        {
            ValorAbertura = 100.005m
        };

        var saldo = CalculadoraSaldoCaixa.Calcular(sessao);

        Assert.Equal(100.01m, saldo);
    }

    [Fact]
    public void Calcular_DeveRejeitarSessaoNula()
    {
        Assert.Throws<ArgumentNullException>(
            () => CalculadoraSaldoCaixa.Calcular(null!));
    }

    private static MovimentacaoCaixa CriarMovimentacao(
        TipoMovimentacaoCaixa tipo,
        decimal valor) =>
        new()
        {
            Tipo = tipo,
            Valor = valor
        };
}
