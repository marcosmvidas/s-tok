using s_tok.Models.Enums;

namespace s_tok.Services.Vendas;

/// <summary>
/// Dados enviados pelo PDV para solicitar a finalização de uma venda.
/// Preços, totais, estoque, loja e sessão de caixa são sempre obtidos no servidor.
/// </summary>
public sealed record FinalizarVendaRequest(
    Guid ChaveIdempotencia,
    IReadOnlyCollection<ItemVendaSolicitado> Itens,
    IReadOnlyCollection<PagamentoVendaSolicitado> Pagamentos);

public sealed record ItemVendaSolicitado(
    int ProdutoId,
    int? ProdutoItemId,
    decimal Quantidade);

public sealed record PagamentoVendaSolicitado(
    FormaPagamento Forma,
    decimal Valor);
