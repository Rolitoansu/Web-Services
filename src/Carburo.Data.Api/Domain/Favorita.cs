namespace Carburo.Data.Api.Domain;

/// <summary>
/// Estación favorita de un usuario. El UserId es el "sub" del JWT emitido por
/// Carburo.Auth: no hay clave foránea porque los usuarios viven en otra BD (otro servicio).
/// </summary>
public class Favorita
{
    public Guid UserId { get; set; }

    public int EstacionId { get; set; }
    public EstacionDeServicio Estacion { get; set; } = null!;

    public DateTimeOffset CreadaEn { get; set; }
}
