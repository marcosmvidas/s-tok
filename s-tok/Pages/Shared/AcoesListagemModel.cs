
namespace s_tok.Pages.Shared;

public class AcoesListagemModel
{
    public string Id { get; set; } = string.Empty;
    public string ParametroRota { get; set; } = "id";

    public string DetalhesPage { get; set; } = string.Empty;
    public string AlterarPage { get; set; } = string.Empty;
    public string ExcluirPage { get; set; } = string.Empty;

    public string TextoDetalhes { get; set; } = "Detalhes";
    public string TextoAlterar { get; set; } = "Alterar";
    public string TextoExcluir { get; set; } = "Excluir";

    public string? PaginaAcao { get; set; }
    public string? TextoAcao { get; set; }
    public string ClasseAcao { get; set; } = "btn btn-primary btn-sm";

    public string? AcaoModalId { get; set; }
    public string? TextoAcaoModal { get; set; }
    public string ClasseAcaoModal { get; set; } = "btn btn-outline-primary btn-sm";

    public string? NomeRegistro { get; set; }
}
