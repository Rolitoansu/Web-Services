using Carburo.Data.Api.Domain;

namespace Carburo.Data.Api.Infrastructure;

/// <summary>
/// Catálogo fijo de combustibles que publica el Ministerio. Se siembra en la BD
/// mediante la migración inicial (HasData). Los códigos son los que usa el Collector.
/// </summary>
public static class CatalogoCombustibles
{
    public static readonly IReadOnlyList<Combustible> Todos =
    [
        new() { Id = 1, Codigo = "G95E5", Nombre = "Gasolina 95 E5", Unidad = "€/l" },
        new() { Id = 2, Codigo = "G95E10", Nombre = "Gasolina 95 E10", Unidad = "€/l" },
        new() { Id = 3, Codigo = "G95E5P", Nombre = "Gasolina 95 E5 Premium", Unidad = "€/l" },
        new() { Id = 4, Codigo = "G95E25", Nombre = "Gasolina 95 E25", Unidad = "€/l" },
        new() { Id = 5, Codigo = "G95E85", Nombre = "Gasolina 95 E85", Unidad = "€/l" },
        new() { Id = 6, Codigo = "G98E5", Nombre = "Gasolina 98 E5", Unidad = "€/l" },
        new() { Id = 7, Codigo = "G98E10", Nombre = "Gasolina 98 E10", Unidad = "€/l" },
        new() { Id = 8, Codigo = "GREN", Nombre = "Gasolina renovable", Unidad = "€/l" },
        new() { Id = 9, Codigo = "GOA", Nombre = "Gasóleo A", Unidad = "€/l" },
        new() { Id = 10, Codigo = "GOAP", Nombre = "Gasóleo Premium", Unidad = "€/l" },
        new() { Id = 11, Codigo = "GOB", Nombre = "Gasóleo B", Unidad = "€/l" },
        new() { Id = 12, Codigo = "DREN", Nombre = "Diésel renovable", Unidad = "€/l" },
        new() { Id = 13, Codigo = "BIOD", Nombre = "Biodiésel", Unidad = "€/l" },
        new() { Id = 14, Codigo = "BIOE", Nombre = "Bioetanol", Unidad = "€/l" },
        new() { Id = 15, Codigo = "GLP", Nombre = "Gases licuados del petróleo", Unidad = "€/l" },
        new() { Id = 16, Codigo = "GNC", Nombre = "Gas natural comprimido", Unidad = "€/kg" },
        new() { Id = 17, Codigo = "GNL", Nombre = "Gas natural licuado", Unidad = "€/kg" },
        new() { Id = 18, Codigo = "BGNC", Nombre = "Biogás natural comprimido", Unidad = "€/kg" },
        new() { Id = 19, Codigo = "BGNL", Nombre = "Biogás natural licuado", Unidad = "€/kg" },
        new() { Id = 20, Codigo = "H2", Nombre = "Hidrógeno", Unidad = "€/kg" },
        new() { Id = 21, Codigo = "ADBLUE", Nombre = "AdBlue", Unidad = "€/l" },
        new() { Id = 22, Codigo = "NH3", Nombre = "Amoniaco", Unidad = "€/kg" },
        new() { Id = 23, Codigo = "MET", Nombre = "Metanol", Unidad = "€/l" }
    ];
}
