using s_tok.Models;
using s_tok.Models.Enums;

namespace s_tok.Rules.Vendas;

public sealed class RegraCancelamentoVenda
{
    public ResultadoRegra Validar(Venda venda)
    {
        ArgumentNullException.ThrowIfNull(venda);

        if (venda.Status == StatusVenda.Cancelada)
            return ResultadoRegra.Reprovado(
                "Esta venda já está cancelada.");

        return ResultadoRegra.Aprovado();
    }
}
