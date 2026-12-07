using System.ComponentModel.DataAnnotations;

namespace MIW.WS.TrabajoFinal.Api.DTOs
{
    public record MunicipalityRefDTO(int Id, string Name);

    /// <summary>Elemento del listado. Price solo se rellena al filtrar por fuelId (precio vigente de ese combustible).</summary>
    public record GasStationDTO(int Id, string Name, string Address, string Locality, string PostalCode,
        MunicipalityRefDTO Municipality, double Latitude, double Longitude, string Schedule, decimal? Price);

    public record GasStationPriceDTO(int FuelId, string FuelCode, string FuelName, decimal Price, DateOnly Date);

    public record GasStationDetailDTO(int Id, int? ExtCode, string Name, string Address, string Locality, string PostalCode,
        MunicipalityRefDTO Municipality, double Latitude, double Longitude, string Schedule,
        string Margin, string Remission, string SaleType, DateTime LastUpdate, List<GasStationPriceDTO> Prices);

    public record GasStationPriceRequest(
        [Range(1, int.MaxValue)] int FuelId,
        [Range(0.001, 99.999)] decimal Price);

    /// <summary>
    /// Representación completa de una estación (POST y PUT). Prices es opcional: si se envía,
    /// registra esos precios con fecha de hoy.
    /// </summary>
    public record GasStationRequest(
        [Required, StringLength(100, MinimumLength = 1)] string Name,
        [Required, StringLength(250, MinimumLength = 1)] string Address,
        [Required, StringLength(100, MinimumLength = 1)] string Locality,
        [Required, RegularExpression(@"^\d{5}$", ErrorMessage = "El código postal debe tener 5 dígitos.")] string PostalCode,
        [Range(1, int.MaxValue)] int MunicipalityId,
        [Range(-90, 90)] double Latitude,
        [Range(-180, 180)] double Longitude,
        [Required, StringLength(250, MinimumLength = 1)] string Schedule,
        [RegularExpression("^[DIN]$", ErrorMessage = "Margin: D, I o N.")] string? Margin,
        [RegularExpression("^(dm|om)$", ErrorMessage = "Remission: dm u om.")] string? Remission,
        [RegularExpression("^[PR]$", ErrorMessage = "SaleType: P o R.")] string? SaleType,
        List<GasStationPriceRequest>? Prices);
}
