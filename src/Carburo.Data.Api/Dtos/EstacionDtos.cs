using System.ComponentModel.DataAnnotations;
using Carburo.Data.Api.Domain;

namespace Carburo.Data.Api.Dtos;

public sealed record MunicipioRefDto(int Id, string Nombre);

/// <summary>Elemento de listado de estaciones.</summary>
public sealed record EstacionResumenDto(
    int Id,
    int ExtCode,
    string Rotulo,
    string Direccion,
    string Localidad,
    string CodigoPostal,
    MunicipioRefDto Municipio,
    double Latitud,
    double Longitud,
    string Horario,
    bool? AbiertaAhora,  // null si el horario no se pudo interpretar
    double? DistanciaKm,     // solo si se indica posición (lat/lon)
    decimal? Precio);        // solo si se filtra por combustible: su precio vigente

public sealed record PrecioActualDto(string Codigo, string Nombre, string Unidad, decimal Precio, DateOnly Fecha);

/// <summary>Detalle completo de una estación con sus precios vigentes.</summary>
public sealed record EstacionDetalleDto(
    int Id,
    int ExtCode,
    string Rotulo,
    string Direccion,
    string Localidad,
    string CodigoPostal,
    MunicipioRefDto Municipio,
    double Latitud,
    double Longitud,
    string Horario,
    bool? AbiertaAhora,
    Margen Margen,
    Remision Remision,
    TipoVenta TipoVenta,
    decimal PorcentajeBioetanol,
    decimal PorcentajeEsterMetilico,
    DateTimeOffset UltimaActualizacion,
    IReadOnlyList<PrecioActualDto> Combustibles);

public sealed record PrecioHistoricoDto(DateOnly Fecha, string Combustible, decimal Precio);

/// <summary>Alta manual de una estación (solo admin).</summary>
public sealed record CrearEstacionDto
{
    [Range(1, int.MaxValue)] public int ExtCode { get; init; }
    [Required, StringLength(100, MinimumLength = 1)] public string Rotulo { get; init; } = "";
    [Required, StringLength(250, MinimumLength = 1)] public string Horario { get; init; } = "";
    [Required, StringLength(250, MinimumLength = 1)] public string Direccion { get; init; } = "";
    [Required, StringLength(100, MinimumLength = 1)] public string Localidad { get; init; } = "";
    [Required, RegularExpression(@"^\d{5}$", ErrorMessage = "El código postal debe tener 5 dígitos.")]
    public string CodigoPostal { get; init; } = "";
    [Range(1, int.MaxValue)] public int MunicipioId { get; init; }
    [Range(-90, 90)] public double Latitud { get; init; }
    [Range(-180, 180)] public double Longitud { get; init; }
    public Margen Margen { get; init; } = Margen.NoAplica;
    public Remision Remision { get; init; } = Remision.Dm;
    public TipoVenta TipoVenta { get; init; } = TipoVenta.Publica;
}

/// <summary>
/// Modificación parcial (PATCH, semántica JSON Merge Patch): solo se cambian
/// las propiedades presentes (no nulas). Solo admin.
/// </summary>
public sealed record ActualizarEstacionDto
{
    [StringLength(100, MinimumLength = 1)] public string? Rotulo { get; init; }
    [StringLength(250, MinimumLength = 1)] public string? Horario { get; init; }
    [StringLength(250, MinimumLength = 1)] public string? Direccion { get; init; }
    [StringLength(100, MinimumLength = 1)] public string? Localidad { get; init; }
    [RegularExpression(@"^\d{5}$", ErrorMessage = "El código postal debe tener 5 dígitos.")]
    public string? CodigoPostal { get; init; }
    [Range(1, int.MaxValue)] public int? MunicipioId { get; init; }
    [Range(-90, 90)] public double? Latitud { get; init; }
    [Range(-180, 180)] public double? Longitud { get; init; }
    public Margen? Margen { get; init; }
    public Remision? Remision { get; init; }
    public TipoVenta? TipoVenta { get; init; }
}
