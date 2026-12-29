using s_tok.Models.Enums;
using s_tok.Rules.Vendas;
using s_tok.Services.Vendas;

namespace s_tok.Tests.Rules.Vendas;

public sealed class RegraFinalizacaoVendaTests
{
    private readonly RegraFinalizacaoVenda _regra = new();

    [Fact]
    public void Validar_DeveAprovarVendaComPagamentoIntegral()
    {
        var resultado = _regra.Validar(
            CriarSolicitacao(),
            totalCalculado: 25m);

        Assert.True(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarSolicitacaoNula()
    {
        var resultado = _regra.Validar(null, 25m);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarVendaSemItens()
    {
        var solicitacao = CriarSolicitacao() with
        {
            Itens = Array.Empty<ItemVendaSolicitado>()
        };

        var resultado = _regra.Validar(solicitacao, 25m);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarVendaSemPagamentos()
    {
        var solicitacao = CriarSolicitacao() with
        {
            Pagamentos = Array.Empty<PagamentoVendaSolicitado>()
        };

        var resultado = _regra.Validar(solicitacao, 25m);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarQuantidadeInvalida()
    {
        var solicitacao = CriarSolicitacao() with
        {
            Itens = [new ItemVendaSolicitado(1, null, 0m)]
        };

        var resultado = _regra.Validar(solicitacao, 25m);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarQuantidadeComMaisDeTresCasas()
    {
        var solicitacao = CriarSolicitacao() with
        {
            Itens = [new ItemVendaSolicitado(1, null, 1.1234m)]
        };

        var resultado = _regra.Validar(solicitacao, 25m);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarItensDuplicados()
    {
        var solicitacao = CriarSolicitacao() with
        {
            Itens =
            [
                new ItemVendaSolicitado(1, null, 1m),
                new ItemVendaSolicitado(1, null, 2m)
            ]
        };

        var resultado = _regra.Validar(solicitacao, 25m);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarPagamentoComMaisDeDuasCasas()
    {
        var solicitacao = CriarSolicitacao() with
        {
            Pagamentos = [new PagamentoVendaSolicitado(FormaPagamento.Dinheiro, 25.001m)]
        };

        var resultado = _regra.Validar(solicitacao, 25m);

        Assert.False(resultado.Permitido);
    }

    [Theory]
    [InlineData(FormaPagamento.Boleto)]
    [InlineData(FormaPagamento.Fiado)]
    public void Validar_DeveRejeitarPagamentoQueDependeDeLiquidacaoPosterior(
        FormaPagamento forma)
    {
        var solicitacao = CriarSolicitacao() with
        {
            Pagamentos = [new PagamentoVendaSolicitado(forma, 25m)]
        };

        var resultado = _regra.Validar(solicitacao, 25m);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarPagamentoDiferenteDoTotal()
    {
        var solicitacao = CriarSolicitacao() with
        {
            Pagamentos = [new PagamentoVendaSolicitado(FormaPagamento.Dinheiro, 20m)]
        };

        var resultado = _regra.Validar(solicitacao, 25m);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarTotalZerado()
    {
        var resultado = _regra.Validar(CriarSolicitacao(), 0m);

        Assert.False(resultado.Permitido);
    }

    private static FinalizarVendaRequest CriarSolicitacao() =>
        new(
            Guid.NewGuid(),
            [new ItemVendaSolicitado(1, null, 1m)],
            [new PagamentoVendaSolicitado(FormaPagamento.Dinheiro, 25m)]);
}
