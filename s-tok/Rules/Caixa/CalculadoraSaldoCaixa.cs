using s_tok.Models;
using s_tok.Models.Enums;

namespace s_tok.Rules.Caixa;

/// <summary>
/// Centraliza o cálculo do saldo físico de uma sessão de caixa.
/// Valores positivos aumentam a gaveta; valores negativos reduzem a gaveta.
/// </summary>
public static class CalculadoraSaldoCaixa
{
    public static decimal Calcular(CaixaSessao sessao)
    {
        ArgumentNullException.ThrowIfNull(sessao);

        var saldo = sessao.ValorAbertura;

        foreach (var movimentacao in sessao.Movimentacoes)
        {
            saldo += movimentacao.Tipo switch
            {
                TipoMovimentacaoCaixa.Suprimento
                    or TipoMovimentacaoCaixa.Venda
                    or TipoMovimentacaoCaixa.AjusteEntrada => movimentacao.Valor,

                TipoMovimentacaoCaixa.Sangria
                    or TipoMovimentacaoCaixa.Devolucao
                    or TipoMovimentacaoCaixa.RetiradaFechamento
                    or TipoMovimentacaoCaixa.AjusteSaida => -movimentacao.Valor,

                _ => 0m
            };
        }

        return decimal.Round(saldo, 2, MidpointRounding.AwayFromZero);
    }
}
