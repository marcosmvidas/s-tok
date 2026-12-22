using s_tok.Models;
using s_tok.Models.Enums;
using s_tok.Rules.Caixa;

namespace s_tok.Tests.Rules.Caixa;

public sealed class RegraMovimentacaoCaixaTests
{
    private readonly RegraMovimentacaoCaixa _regra = new();

    [Fact]
    public void Validar_DeveAprovarSuprimentoValido()
    {
        var resultado = _regra.Validar(
            CriarSessaoAberta(),
            TipoMovimentacaoCaixa.Suprimento,
            50m,
            "Fundo adicional",
            100m,
            possuiPermissaoDeAjuste: false);

        Assert.True(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarValorZerado()
    {
        var resultado = _regra.Validar(
            CriarSessaoAberta(),
            TipoMovimentacaoCaixa.Suprimento,
            0m,
            "Fundo adicional",
            100m,
            possuiPermissaoDeAjuste: false);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarMovimentacaoComMaisDeDuasCasas()
    {
        var resultado = _regra.Validar(
            CriarSessaoAberta(),
            TipoMovimentacaoCaixa.Sangria,
            10.123m,
            "Retirada",
            100m,
            possuiPermissaoDeAjuste: false);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarSangriaAcimaDoSaldo()
    {
        var resultado = _regra.Validar(
            CriarSessaoAberta(),
            TipoMovimentacaoCaixa.Sangria,
            101m,
            "Retirada",
            100m,
            possuiPermissaoDeAjuste: false);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarAjusteSemPermissao()
    {
        var resultado = _regra.Validar(
            CriarSessaoAberta(),
            TipoMovimentacaoCaixa.AjusteEntrada,
            10m,
            "Correção",
            100m,
            possuiPermissaoDeAjuste: false);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarVendaManual()
    {
        var resultado = _regra.Validar(
            CriarSessaoAberta(),
            TipoMovimentacaoCaixa.Venda,
            10m,
            "Venda",
            100m,
            possuiPermissaoDeAjuste: true);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarSessaoFechada()
    {
        var sessao = CriarSessaoAberta();
        sessao.FechadoEm = DateTime.UtcNow;

        var resultado = _regra.Validar(
            sessao,
            TipoMovimentacaoCaixa.Suprimento,
            10m,
            "Fundo adicional",
            100m,
            possuiPermissaoDeAjuste: false);

        Assert.False(resultado.Permitido);
    }

    [Fact]
    public void Validar_DeveRejeitarMotivoVazio()
    {
        var resultado = _regra.Validar(
            CriarSessaoAberta(),
            TipoMovimentacaoCaixa.Suprimento,
            10m,
            " ",
            100m,
            possuiPermissaoDeAjuste: false);

        Assert.False(resultado.Permitido);
    }

    private static CaixaSessao CriarSessaoAberta() => new();
}
