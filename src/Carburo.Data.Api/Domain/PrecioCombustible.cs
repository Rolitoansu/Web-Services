namespace Carburo.Data.Api.Domain;

/// <summary>
/// Histórico de precios: un precio por estación, combustible y día
/// (clave compuesta, igual que en Carburo).
/// </summary>
public class PrecioCombustible
{
    public int EstacionId { get; set; }
    public EstacionDeServicio Estacion { get; set; } = null!;

    public int CombustibleId { get; set; }
    public Combustible Combustible { get; set; } = null!;

    public DateOnly Fecha { get; set; }

    public decimal Precio { get; set; }
}
