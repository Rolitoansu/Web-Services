namespace MIW.WS.TrabajoFinal.Api.Model
{
    public class Combustible
    {
        public int CombustibleId { get; set; }

        /// <summary>Código corto usado en la API y en gRPC (GOA, G95E5…).</summary>
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
    }
}
