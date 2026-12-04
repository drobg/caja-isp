namespace CajaIsp.Application.Common;

/// <summary>Resultado paginado estándar para los listados.</summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

/// <summary>Parámetros de paginación/búsqueda de los listados (query string).</summary>
public record PageQuery(int Page = 1, int PageSize = 10, string? Search = null)
{
    public int SafePage => Page < 1 ? 1 : Page;
    public int SafePageSize => PageSize is < 1 or > 100 ? 10 : PageSize;
    public int Skip => (SafePage - 1) * SafePageSize;
}
