namespace Carburo.Data.Api.Dtos;

public sealed record CombustibleDto(string Codigo, string Nombre, string Unidad);

public sealed record MunicipioDto(int Id, string Nombre, int NumeroEstaciones);

/// <summary>Estadísticas de precio vigente de un combustible en Asturias.</summary>
public sealed record EstadisticasCombustibleDto(
    string Codigo,
    string Nombre,
    string Unidad,
    int NumeroEstaciones,
    decimal? PrecioMinimo,
    decimal? PrecioMaximo,
    decimal? PrecioMedio,
    DateOnly? Fecha);
