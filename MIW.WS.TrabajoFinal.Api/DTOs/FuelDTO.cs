using System.ComponentModel.DataAnnotations;

namespace MIW.WS.TrabajoFinal.Api.DTOs
{
    public record FuelDTO(int Id, string Code, string Name);

    /// <summary>Edición parcial: solo se cambian los campos enviados.</summary>
    public record FuelPatchRequest(
        [StringLength(10, MinimumLength = 1)] string? Code,
        [StringLength(100, MinimumLength = 1)] string? Name);
}
