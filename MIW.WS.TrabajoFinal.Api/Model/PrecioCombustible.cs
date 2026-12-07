namespace MIW.WS.TrabajoFinal.Api.Model
{
    /// <summary>Histórico: un precio por estación, combustible y día.</summary>
    public class PrecioCombustible
    {
        public long PrecioCombustibleId { get; set; }

        public int EstacionDeServicioId { get; set; }
        public EstacionDeServicio EstacionDeServicio { get; set; } = null!;

        public int CombustibleId { get; set; }
        public Combustible Combustible { get; set; } = null!;

        public DateOnly Fecha { get; set; }
        public decimal Precio { get; set; }
    }
}
