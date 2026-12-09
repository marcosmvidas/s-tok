namespace s_tok.Pages.Shared;

/// <summary>
/// Metadados da paginação utilizados pela grid compartilhada.
/// </summary>
public sealed class PaginacaoModel
{
    public const int TamanhoPaginaPadrao = 10;

    public int PaginaAtual { get; set; } = 1;
    public int TamanhoPagina { get; set; } = TamanhoPaginaPadrao;
    public int TotalRegistros { get; set; }
    public int TotalPaginas { get; set; }
    public string ParametroPagina { get; set; } = "pagina";
}
