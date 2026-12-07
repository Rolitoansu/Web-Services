namespace Carburo.Data.Api.Domain;

/// <summary>Municipio de Asturias. El Id es el IDMunicipio del Ministerio.</summary>
public class Municipio
{
    public int Id { get; set; }
    public required string Nombre { get; set; }

    public ICollection<EstacionDeServicio> Estaciones { get; } = new List<EstacionDeServicio>();
}
