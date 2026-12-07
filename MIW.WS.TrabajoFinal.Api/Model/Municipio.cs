namespace MIW.WS.TrabajoFinal.Api.Model
{
    public class Municipio
    {
        /// <summary>IDMunicipio del Ministerio.</summary>
        public int MunicipioId { get; set; }
        public string Nombre { get; set; } = string.Empty;

        public ICollection<EstacionDeServicio> Estaciones { get; set; } = new List<EstacionDeServicio>();
    }
}
