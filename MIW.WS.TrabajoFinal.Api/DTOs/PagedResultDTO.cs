namespace MIW.WS.TrabajoFinal.Api.DTOs
{
    public record PagedResultDTO<T>(IEnumerable<T> Items, int Page, int PageSize, int TotalItems, int TotalPages);
}
