namespace s_tok.Services.Autorizacao;

public static class PermissoesSistema
{
    public const string TipoClaim = "permissao";

    public const string VendasCancelar = "Vendas.Cancelar";
    public const string VendasAprovarCancelamento = "Vendas.AprovarCancelamento";
    public const string VendasDevolver = "Vendas.Devolver";
    public const string CaixaRealizarSangria = "Caixa.RealizarSangria";
    public const string CaixaAprovarSangria = "Caixa.AprovarSangria";
    public const string EstoqueAjustar = "Estoque.Ajustar";

    public static IReadOnlyCollection<string> Todas { get; } =
    [
        VendasCancelar,
        VendasAprovarCancelamento,
        VendasDevolver,
        CaixaRealizarSangria,
        CaixaAprovarSangria,
        EstoqueAjustar
    ];
}
