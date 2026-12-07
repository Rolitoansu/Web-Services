using System.ComponentModel.DataAnnotations;

namespace MIW.WS.TrabajoFinal.Api.DTOs
{
    public record MunicipalityDTO(int Id, string Name, int GasStationCount);

    /// <summary>Alta de municipio. Si no se indica Id se asigna el siguiente libre.</summary>
    public record MunicipalityCreateRequest(
        [Range(1, int.MaxValue)] int? Id,
        [Required, StringLength(100, MinimumLength = 1)] string Name);

    /// <summary>Edición parcial: solo se cambian los campos enviados.</summary>
    public record MunicipalityPatchRequest([StringLength(100, MinimumLength = 1)] string? Name);
}
