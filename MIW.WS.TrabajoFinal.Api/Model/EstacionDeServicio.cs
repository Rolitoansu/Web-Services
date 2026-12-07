namespace MIW.WS.TrabajoFinal.Api.Model
{
    public class EstacionDeServicio : IEquatable<EstacionDeServicio?>
    {
        public int EstacionDeServicioId { get; set; }

        /// <summary>IDEESS del Ministerio (único). Nulo en las estaciones creadas por un administrador.</summary>
        public int? ExtCode { get; set; }

        public string Rotulo { get; set; } = string.Empty;
        public string Horario { get; set; } = string.Empty;
        public string Direccion { get; set; } = string.Empty;
        public string Localidad { get; set; } = string.Empty;
        public string CodigoPostal { get; set; } = string.Empty;
        public double Latitud { get; set; }
        public double Longitud { get; set; }
        public string Margen { get; set; } = string.Empty;
        public string Remision { get; set; } = string.Empty;
        public string TipoVenta { get; set; } = string.Empty;
        public DateTime UltimaActualizacion { get; set; } = DateTime.Now;

        public int MunicipioId { get; set; }
        public Municipio Municipio { get; set; } = null!;

        public ICollection<PrecioCombustible> Precios { get; set; } = new List<PrecioCombustible>();

        public override bool Equals(object? obj) => Equals(obj as EstacionDeServicio);

        public bool Equals(EstacionDeServicio? other) => other is not null && EstacionDeServicioId == other.EstacionDeServicioId;

        public override int GetHashCode() => HashCode.Combine(EstacionDeServicioId);
    }
}
