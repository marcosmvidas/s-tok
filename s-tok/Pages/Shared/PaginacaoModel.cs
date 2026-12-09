namespace s_tok.Pages.Shared;

public sealed class PaginacaoModel
{
    public const int TamanhoPaginaPadrao = 6;

    public int PaginaAtual { get; set; } = 1;
    public int TamanhoPagina { get; set; } = TamanhoPaginaPadrao;
    public int TotalRegistros { get; set; }
    public int TotalPaginas { get; set; }
    public string ParametroPagina { get; set; } = "pagina";
}
