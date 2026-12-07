namespace MIW.WS.TrabajoFinal.Logging.DTOs
{
    public record PagedResultDTO<T>(IEnumerable<T> Items, int Page, int PageSize, int TotalItems, int TotalPages);
}
