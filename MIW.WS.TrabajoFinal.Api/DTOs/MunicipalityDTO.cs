using System.ComponentModel.DataAnnotations;

namespace MIW.WS.TrabajoFinal.Api.DTOs
{
    public record MunicipalityDTO(int Id, string Name, int GasStationCount);

    public record MunicipalityCreateRequest(
        [Range(1, int.MaxValue)] int? Id,
        [Required, StringLength(100, MinimumLength = 1)] string Name);

    public record MunicipalityPatchRequest([StringLength(100, MinimumLength = 1)] string? Name);
}
