using Microsoft.EntityFrameworkCore;

namespace s_tok.Pages.Shared;

/// <summary>
/// Resultado de uma consulta paginada.
/// </summary>
public sealed class ResultadoPaginado<T>
{
    public IReadOnlyList<T> Itens { get; }
    public PaginacaoModel Paginacao { get; }

    public ResultadoPaginado(
        IReadOnlyList<T> itens,
        PaginacaoModel paginacao)
    {
        Itens = itens;
        Paginacao = paginacao;
    }
}

/// <summary>
/// Aplica paginação no banco antes de materializar os registros.
/// </summary>
public static class PaginacaoHelper
{
    public static async Task<ResultadoPaginado<T>> PaginarAsync<T>(
        IQueryable<T> consulta,
        int paginaSolicitada,
        int tamanhoPagina = PaginacaoModel.TamanhoPaginaPadrao)
    {
        if (tamanhoPagina <= 0)
            throw new ArgumentOutOfRangeException(nameof(tamanhoPagina));

        var totalRegistros = await consulta.CountAsync();

        var totalPaginas = (int)Math.Ceiling(
            totalRegistros / (double)tamanhoPagina);

        var paginaAtual = totalPaginas == 0
            ? 1
            : Math.Clamp(paginaSolicitada, 1, totalPaginas);

        var itens = await consulta
            .Skip((paginaAtual - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .ToListAsync();

        var paginacao = new PaginacaoModel
        {
            PaginaAtual = paginaAtual,
            TamanhoPagina = tamanhoPagina,
            TotalRegistros = totalRegistros,
            TotalPaginas = totalPaginas
        };

        return new ResultadoPaginado<T>(itens, paginacao);
    }
}
