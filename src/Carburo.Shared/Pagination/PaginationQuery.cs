using System.ComponentModel.DataAnnotations;

namespace Carburo.Shared.Pagination;

/// <summary>Parámetros de paginación por query string: <c>?page=1&amp;pageSize=20</c>.</summary>
public class PaginationQuery
{
    public const int MaxPageSize = 100;

    /// <summary>Página solicitada (empieza en 1).</summary>
    [Range(1, int.MaxValue, ErrorMessage = "page debe ser mayor o igual que 1.")]
    public int Page { get; set; } = 1;

    /// <summary>Elementos por página (1-100).</summary>
    [Range(1, MaxPageSize, ErrorMessage = "pageSize debe estar entre 1 y 100.")]
    public int PageSize { get; set; } = 20;
}
