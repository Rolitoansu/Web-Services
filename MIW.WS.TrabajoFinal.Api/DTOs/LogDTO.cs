namespace MIW.WS.TrabajoFinal.Api.DTOs
{
    public record LogDTO(long Id, string Service, string Resource, string Method, string Message, string Level, DateTime Date);
}
