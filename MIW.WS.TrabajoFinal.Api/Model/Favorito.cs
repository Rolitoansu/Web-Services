namespace MIW.WS.TrabajoFinal.Api.Model
{
    /// <summary>
    /// Estación favorita de un usuario. UserId es el "sub" del token emitido por el servicio Auth:
    /// no hay clave foránea porque los usuarios viven en la base de datos de otro microservicio.
    /// </summary>
    public class Favorito
    {
        public long UserId { get; set; }

        public int EstacionDeServicioId { get; set; }
        public EstacionDeServicio EstacionDeServicio { get; set; } = null!;

        public DateTime FechaAlta { get; set; } = DateTime.Now;
    }
}
