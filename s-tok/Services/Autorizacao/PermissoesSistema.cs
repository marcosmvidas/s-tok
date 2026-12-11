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

    public sealed record Definicao(
        string Codigo,
        string Modulo,
        string Descricao);

    public static IReadOnlyList<Definicao> Catalogo { get; } =
    [
        new(VendasCancelar, "Vendas", "Solicitar cancelamento de venda"),
        new(VendasAprovarCancelamento, "Vendas", "Aprovar cancelamento de venda"),
        new(VendasDevolver, "Vendas", "Autorizar devolução"),
        new(CaixaRealizarSangria, "Caixa", "Realizar sangria"),
        new(CaixaAprovarSangria, "Caixa", "Aprovar sangria"),
        new(EstoqueAjustar, "Estoque", "Ajustar estoque")
    ];

    public static IReadOnlyCollection<string> Todas { get; } =
        Catalogo.Select(permissao => permissao.Codigo).ToArray();
}
