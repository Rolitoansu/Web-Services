using Microsoft.EntityFrameworkCore;

namespace MIW.WS.TrabajoFinal.Api.DTOs
{
    /// <summary>Respuesta común de todos los listados paginados.</summary>
    public record PagedResultDTO<T>(IEnumerable<T> Items, int Page, int Limit, int TotalItems, int TotalPages)
    {
        public const int MaxLimit = 100;

        public static async Task<PagedResultDTO<T>> CreateAsync(IQueryable<T> query, int page, int limit)
        {
            var total = await query.CountAsync();
            var items = await query.Skip((page - 1) * limit).Take(limit).ToListAsync();
            return new PagedResultDTO<T>(items, page, limit, total, (int)Math.Ceiling(total / (double)limit));
        }
    }
}
