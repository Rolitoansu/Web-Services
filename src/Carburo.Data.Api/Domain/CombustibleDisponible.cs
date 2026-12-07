namespace Carburo.Data.Api.Domain;

/// <summary>
/// Combustibles que ofrece hoy una estación con su precio vigente. Es una vista
/// "actual" desnormalizada del histórico para que filtrar y ordenar por precio sea barato.
/// </summary>
public class CombustibleDisponible
{
    public int EstacionId { get; set; }
    public EstacionDeServicio Estacion { get; set; } = null!;

    public int CombustibleId { get; set; }
    public Combustible Combustible { get; set; } = null!;

    public decimal PrecioActual { get; set; }

    /// <summary>Fecha del dato de precio vigente.</summary>
    public DateOnly Fecha { get; set; }
}
