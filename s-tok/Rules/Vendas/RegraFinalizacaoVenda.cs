using s_tok.Models.Enums;
using s_tok.Rules;
using s_tok.Services.Vendas;

namespace s_tok.Rules.Vendas;

/// <summary>
/// Valida os dados mínimos da finalização antes de consultar e persistir a venda.
/// Os valores comerciais definitivos devem ser recalculados pelo servidor.
/// </summary>
public sealed class RegraFinalizacaoVenda
{
    private const decimal QuantidadeMaxima = 999999999999999.999m;
    private const decimal ValorMonetarioMaximo = 9999999999999999.99m;

    public ResultadoRegra Validar(
        FinalizarVendaRequest? solicitacao,
        decimal totalCalculado)
    {
        if (solicitacao is null)
            return ResultadoRegra.Reprovado("Os dados da venda não foram informados.");

        if (solicitacao.Itens is null || solicitacao.Itens.Count == 0)
            return ResultadoRegra.Reprovado("Adicione pelo menos um produto à venda.");

        if (solicitacao.Pagamentos is null || solicitacao.Pagamentos.Count == 0)
            return ResultadoRegra.Reprovado("Informe pelo menos uma forma de pagamento.");

        if (totalCalculado <= 0 || totalCalculado > ValorMonetarioMaximo
            || totalCalculado != decimal.Round(totalCalculado, 2, MidpointRounding.AwayFromZero))
            return ResultadoRegra.Reprovado("O total calculado da venda é inválido.");

        foreach (var item in solicitacao.Itens)
        {
            if (item.ProdutoId <= 0 || item.ProdutoItemId is <= 0)
                return ResultadoRegra.Reprovado("Existe um produto inválido na venda.");

            if (item.Quantidade <= 0
                || item.Quantidade > QuantidadeMaxima
                || item.Quantidade != decimal.Round(
                    item.Quantidade, 3, MidpointRounding.AwayFromZero))
                return ResultadoRegra.Reprovado(
                    "As quantidades devem ser positivas e possuir no máximo três casas decimais.");
        }

        var itensDuplicados = solicitacao.Itens
            .GroupBy(item => new { item.ProdutoId, item.ProdutoItemId })
            .Any(grupo => grupo.Count() > 1);

        if (itensDuplicados)
            return ResultadoRegra.Reprovado(
                "Remova os itens duplicados antes de finalizar a venda.");

        foreach (var pagamento in solicitacao.Pagamentos)
        {
            if (pagamento.Valor <= 0
                || pagamento.Valor > ValorMonetarioMaximo
                || pagamento.Valor != decimal.Round(
                    pagamento.Valor, 2, MidpointRounding.AwayFromZero))
                return ResultadoRegra.Reprovado(
                    "Os valores dos pagamentos devem ser positivos e possuir no máximo duas casas decimais.");

            if (pagamento.Forma is not (
                FormaPagamento.Dinheiro
                or FormaPagamento.Pix
                or FormaPagamento.CartaoDebito
                or FormaPagamento.CartaoCredito))
                return ResultadoRegra.Reprovado(
                    "Esta forma de pagamento ainda não está habilitada para liquidação no PDV.");
        }

        var totalPago = decimal.Round(
            solicitacao.Pagamentos.Sum(pagamento => pagamento.Valor),
            2,
            MidpointRounding.AwayFromZero);

        if (totalPago != totalCalculado)
            return ResultadoRegra.Reprovado(
                "A soma dos pagamentos deve ser igual ao total da venda.");

        return ResultadoRegra.Aprovado();
    }
}
