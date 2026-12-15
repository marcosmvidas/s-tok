using s_tok.Models;

namespace s_tok.Rules.Caixa;

/// <summary>
/// Regras puras para abertura e fechamento de sessões de caixa.
/// </summary>
public sealed class RegraAberturaFechamentoCaixa
{
    public ResultadoRegra ValidarAbertura(decimal valorAbertura)
    {
        if (valorAbertura < 0)
            return ResultadoRegra.Reprovado(
                "O valor inicial não pode ser negativo.");

        if (valorAbertura != decimal.Round(
            valorAbertura, 2, MidpointRounding.AwayFromZero))
            return ResultadoRegra.Reprovado(
                "O valor inicial deve possuir no máximo duas casas decimais.");

        return ResultadoRegra.Aprovado();
    }

    public ResultadoRegra ValidarFechamento(
        CaixaSessao sessao,
        decimal valorContado,
        string? motivoFechamento,
        decimal saldoEsperado)
    {
        ArgumentNullException.ThrowIfNull(sessao);

        if (sessao.FechadoEm.HasValue)
            return ResultadoRegra.Reprovado(
                "Esta sessão de caixa já foi fechada.");

        if (valorContado < 0)
            return ResultadoRegra.Reprovado(
                "O valor contado não pode ser negativo.");

        if (valorContado != decimal.Round(
            valorContado, 2, MidpointRounding.AwayFromZero))
            return ResultadoRegra.Reprovado(
                "O valor contado deve possuir no máximo duas casas decimais.");

        var diferenca = valorContado - saldoEsperado;

        if (diferenca != 0 && string.IsNullOrWhiteSpace(motivoFechamento))
            return ResultadoRegra.Reprovado(
                "Informe o motivo da diferença encontrada no fechamento.");

        if (motivoFechamento is not null && motivoFechamento.Trim().Length > 250)
            return ResultadoRegra.Reprovado(
                "O motivo do fechamento deve possuir no máximo 250 caracteres.");

        return ResultadoRegra.Aprovado();
    }
}