namespace s_tok.Rules;

public sealed record ResultadoRegra(bool Permitido, string? Motivo = null)
{
    public static ResultadoRegra Aprovado() => new(true);

    public static ResultadoRegra Reprovado(string motivo) =>
        new(false, motivo);
}
