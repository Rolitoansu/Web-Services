using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Carburo.Shared.Pagination;

public static class PaginationExtensions
{
    /// <summary>Ejecuta la consulta paginada en la BD (COUNT + OFFSET/FETCH).</summary>
    public static async Task<PagedResponse<T>> ToPagedResponseAsync<T>(this IQueryable<T> query, int page, int pageSize,
        CancellationToken cancellationToken = default)
    {
        var total = await query.LongCountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return new PagedResponse<T>(items, page, pageSize, total);
    }

    /// <summary>Pagina una colección ya cargada en memoria.</summary>
    public static PagedResponse<T> ToPagedResponse<T>(this IReadOnlyCollection<T> source, int page, int pageSize) =>
        new(source.Skip((page - 1) * pageSize).Take(pageSize).ToList(), page, pageSize, source.Count);

    /// <summary>
    /// Añade las cabeceras de paginación: <c>X-Total-Count</c> y <c>Link</c> (RFC 8288)
    /// con las relaciones first, prev, next y last, conservando el resto de filtros.
    /// </summary>
    public static void AddPaginationHeaders<T>(this HttpResponse response, PagedResponse<T> page)
    {
        var request = response.HttpContext.Request;
        response.Headers["X-Total-Count"] = page.TotalItems.ToString();

        var links = new List<string> { Link(request, 1, page.PageSize, "first") };
        if (page.HasPrevious) links.Add(Link(request, page.Page - 1, page.PageSize, "prev"));
        if (page.HasNext) links.Add(Link(request, page.Page + 1, page.PageSize, "next"));
        if (page.TotalPages > 0) links.Add(Link(request, page.TotalPages, page.PageSize, "last"));

        response.Headers.Append("Link", string.Join(", ", links));
    }

    private static string Link(HttpRequest request, int page, int pageSize, string rel)
    {
        var query = QueryHelpers.ParseQuery(request.QueryString.Value)
            .Where(kv => !kv.Key.Equals("page", StringComparison.OrdinalIgnoreCase)
                         && !kv.Key.Equals("pageSize", StringComparison.OrdinalIgnoreCase))
            .SelectMany(kv => kv.Value.Select(v => new KeyValuePair<string, string>(kv.Key, v ?? "")))
            .Append(new("page", page.ToString()))
            .Append(new("pageSize", pageSize.ToString()));

        var url = UriHelper.BuildAbsolute(request.Scheme, request.Host, request.PathBase, request.Path,
            new QueryBuilder(query).ToQueryString());
        return $"<{url}>; rel=\"{rel}\"";
    }
}
