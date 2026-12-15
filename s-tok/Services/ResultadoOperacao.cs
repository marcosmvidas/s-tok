namespace s_tok.Services;

/// <summary>
/// Resultado simples de uma operação de aplicação, sem expor exceções internas.
/// </summary>
public sealed record ResultadoOperacao<T>(
    bool Sucesso,
    T? Dados = default,
    string? Erro = null)
{
    public static ResultadoOperacao<T> Concluida(T dados) =>
        new(true, dados);

    public static ResultadoOperacao<T> Falhou(string erro) =>
        new(false, default, erro);
}
