using System.ComponentModel.DataAnnotations;
using Carburo.Shared.Pagination;

namespace Carburo.Data.Api.Dtos;

/// <summary>
/// Filtros, ordenación y paginación del listado de estaciones (todos por query string).
/// </summary>
public sealed class EstacionesQuery : PaginationQuery, IValidatableObject
{
    public static readonly string[] OrdenesValidos = ["rotulo", "precio", "distancia", "municipio"];

    /// <summary>Texto libre sobre rótulo, dirección o localidad.</summary>
    [StringLength(100)]
    public string? Q { get; set; }

    /// <summary>Id del municipio (IDMunicipio del Ministerio).</summary>
    public int? MunicipioId { get; set; }

    /// <summary>Código postal exacto.</summary>
    [RegularExpression(@"^\d{5}$")]
    public string? CodigoPostal { get; set; }

    /// <summary>Código de combustible: solo estaciones que lo venden (p.ej. GOA, G95E5).</summary>
    [StringLength(10)]
    public string? Combustible { get; set; }

    /// <summary>Precio mínimo del combustible indicado (requiere combustible).</summary>
    [Range(0, 100)]
    public decimal? PrecioMin { get; set; }

    /// <summary>Precio máximo del combustible indicado (requiere combustible).</summary>
    [Range(0, 100)]
    public decimal? PrecioMax { get; set; }

    /// <summary>true = solo abiertas ahora, false = solo cerradas.</summary>
    public bool? Abierta { get; set; }

    /// <summary>Solo venta al público (excluye venta restringida a socios).</summary>
    public bool? SoloVentaPublica { get; set; }

    /// <summary>Latitud del punto de referencia (para distancia).</summary>
    [Range(-90, 90)]
    public double? Lat { get; set; }

    /// <summary>Longitud del punto de referencia (para distancia).</summary>
    [Range(-180, 180)]
    public double? Lon { get; set; }

    /// <summary>Radio de búsqueda en km alrededor de lat/lon.</summary>
    [Range(0.1, 200)]
    public double? RadioKm { get; set; }

    /// <summary>
    /// Ordenación: rotulo, precio, distancia o municipio. Prefijo "-" para descendente
    /// (p.ej. <c>sort=-precio</c>). Por defecto: rotulo.
    /// </summary>
    public string? Sort { get; set; }

    public bool TienePosicion => Lat.HasValue && Lon.HasValue;

    public (string Campo, bool Descendente) Orden
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Sort)) return ("rotulo", false);
            var desc = Sort.StartsWith('-');
            return (Sort.TrimStart('-', '+').ToLowerInvariant(), desc);
        }
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Lat.HasValue != Lon.HasValue)
            yield return new ValidationResult("lat y lon deben indicarse juntos.", [nameof(Lat), nameof(Lon)]);

        if (RadioKm.HasValue && !TienePosicion)
            yield return new ValidationResult("radioKm requiere lat y lon.", [nameof(RadioKm)]);

        if ((PrecioMin.HasValue || PrecioMax.HasValue) && string.IsNullOrWhiteSpace(Combustible))
            yield return new ValidationResult("precioMin/precioMax requieren combustible.", [nameof(Combustible)]);

        if (PrecioMin > PrecioMax)
            yield return new ValidationResult("precioMin no puede ser mayor que precioMax.", [nameof(PrecioMin)]);

        var (campo, _) = Orden;
        if (!OrdenesValidos.Contains(campo))
            yield return new ValidationResult(
                $"sort no válido. Valores permitidos: {string.Join(", ", OrdenesValidos)} (prefijo '-' para descendente).",
                [nameof(Sort)]);
        else if (campo == "precio" && string.IsNullOrWhiteSpace(Combustible))
            yield return new ValidationResult("sort=precio requiere combustible.", [nameof(Sort)]);
        else if (campo == "distancia" && !TienePosicion)
            yield return new ValidationResult("sort=distancia requiere lat y lon.", [nameof(Sort)]);
    }
}

/// <summary>Filtros del histórico de precios de una estación.</summary>
public sealed class HistoricoPreciosQuery : PaginationQuery, IValidatableObject
{
    [StringLength(10)]
    public string? Combustible { get; set; }

    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Desde > Hasta)
            yield return new ValidationResult("desde no puede ser posterior a hasta.", [nameof(Desde)]);
    }
}

public sealed class MunicipiosQuery : PaginationQuery
{
    [StringLength(100)]
    public string? Q { get; set; }
}
