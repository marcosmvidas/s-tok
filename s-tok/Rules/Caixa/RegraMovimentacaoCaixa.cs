using s_tok.Models;
using s_tok.Models.Enums;
using s_tok.Rules;

namespace s_tok.Rules.Caixa;

/// <summary>
/// Valida as regras de negócio para movimentações manuais do caixa.
/// Não acessa banco de dados nem depende de infraestrutura.
/// </summary>
public sealed class RegraMovimentacaoCaixa
{
    public ResultadoRegra Validar(
        CaixaSessao sessao,
        TipoMovimentacaoCaixa tipo,
        decimal valor,
        string? motivo,
        decimal saldoDisponivel,
        bool possuiPermissaoDeAjuste)
    {
        ArgumentNullException.ThrowIfNull(sessao);

        if (sessao.FechadoEm.HasValue)
            return ResultadoRegra.Reprovado(
                "Não é possível movimentar um caixa que já foi fechado.");

        if (valor <= 0)
            return ResultadoRegra.Reprovado(
                "O valor da movimentação deve ser maior que zero.");

        if (valor != decimal.Round(valor, 2, MidpointRounding.AwayFromZero))
            return ResultadoRegra.Reprovado(
                "O valor deve possuir no máximo duas casas decimais.");

        if (string.IsNullOrWhiteSpace(motivo))
            return ResultadoRegra.Reprovado(
                "Informe o motivo da movimentação.");

        if (motivo.Trim().Length > 250)
            return ResultadoRegra.Reprovado(
                "O motivo deve possuir no máximo 250 caracteres.");

        if (tipo is not TipoMovimentacaoCaixa.Suprimento
            and not TipoMovimentacaoCaixa.Sangria
            and not TipoMovimentacaoCaixa.AjusteEntrada
            and not TipoMovimentacaoCaixa.AjusteSaida)
        {
            return ResultadoRegra.Reprovado(
                "Este tipo de movimentação é reservado aos fluxos automáticos do PDV.");
        }

        var ehAjuste = tipo is TipoMovimentacaoCaixa.AjusteEntrada
            or TipoMovimentacaoCaixa.AjusteSaida;

        if (ehAjuste && !possuiPermissaoDeAjuste)
            return ResultadoRegra.Reprovado(
                "Você não possui permissão para realizar ajustes no caixa.");

        var reduzSaldo = tipo is TipoMovimentacaoCaixa.Sangria
            or TipoMovimentacaoCaixa.AjusteSaida;

        if (reduzSaldo && valor > saldoDisponivel)
            return ResultadoRegra.Reprovado(
                "O valor informado é maior que o saldo disponível no caixa.");

        return ResultadoRegra.Aprovado();
    }
}
