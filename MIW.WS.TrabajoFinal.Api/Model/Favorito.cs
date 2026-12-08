namespace MIW.WS.TrabajoFinal.Api.Model
{
    public class Favorito
    {
        public long UserId { get; set; }

        public int EstacionDeServicioId { get; set; }
        public EstacionDeServicio EstacionDeServicio { get; set; } = null!;

        public DateTime FechaAlta { get; set; } = DateTime.Now;
    }
}
