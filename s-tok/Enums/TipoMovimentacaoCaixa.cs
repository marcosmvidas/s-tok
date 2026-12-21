using System.ComponentModel.DataAnnotations;

namespace s_tok.Models.Enums;

/// <summary>
/// Tipos de movimentação do dinheiro físico na gaveta do caixa.
/// Movimentos de venda e devolução serão gerados pelo fluxo transacional do PDV.
/// </summary>
public enum TipoMovimentacaoCaixa
{
    [Display(Name = "Suprimento")]
    Suprimento = 1,

    [Display(Name = "Sangria")]
    Sangria = 2,

    [Display(Name = "Venda em dinheiro")]
    Venda = 3,

    [Display(Name = "Devolução em dinheiro")]
    Devolucao = 4,

    [Display(Name = "Ajuste de entrada")]
    AjusteEntrada = 5,

    [Display(Name = "Ajuste de saída")]
    AjusteSaida = 6,

    [Display(Name = "Retirada no fechamento")]
    RetiradaFechamento = 7
}
