namespace Carburo.Data.Api.Domain;

/// <summary>Tipo de combustible (catálogo fijo sembrado en la migración inicial).</summary>
public class Combustible
{
    public int Id { get; set; }

    /// <summary>Código corto estable usado en la API y en gRPC (p.ej. "GOA", "G95E5").</summary>
    public required string Codigo { get; set; }

    public required string Nombre { get; set; }

    /// <summary>Unidad del precio: "€/l" o "€/kg".</summary>
    public required string Unidad { get; set; }
}
