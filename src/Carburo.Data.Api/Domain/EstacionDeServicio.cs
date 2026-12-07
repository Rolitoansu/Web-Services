using NetTopologySuite.Geometries;

namespace Carburo.Data.Api.Domain;

/// <summary>Estación de servicio (EESS) terrestre.</summary>
public class EstacionDeServicio
{
    /// <summary>SRID de WGS84 (lat/lon GPS), el que usa el Ministerio.</summary>
    public const int Srid = 4326;

    public int Id { get; set; }

    /// <summary>IDEESS del Ministerio: clave natural, única.</summary>
    public int ExtCode { get; set; }

    public required string Rotulo { get; set; }
    public required string Horario { get; set; }
    public required string Direccion { get; set; }
    public required string Localidad { get; set; }
    public required string CodigoPostal { get; set; }

    public int MunicipioId { get; set; }
    public Municipio Municipio { get; set; } = null!;

    /// <summary>Punto geográfico (SQL Server <c>geography</c>). X = longitud, Y = latitud.</summary>
    public required Point Ubicacion { get; set; }

    public Margen Margen { get; set; }
    public Remision Remision { get; set; }
    public TipoVenta TipoVenta { get; set; }

    public decimal PorcentajeBioetanol { get; set; }
    public decimal PorcentajeEsterMetilico { get; set; }

    /// <summary>Última vez que cambió algún dato o precio de la estación.</summary>
    public DateTimeOffset UltimaActualizacion { get; set; }

    /// <summary>
    /// <c>rowversion</c> de SQL Server: token de concurrencia optimista y base del ETag
    /// (If-None-Match → 304, If-Match → 412).
    /// </summary>
    public byte[] RowVersion { get; set; } = [];

    public ICollection<CombustibleDisponible> CombustiblesDisponibles { get; } = new List<CombustibleDisponible>();
    public ICollection<PrecioCombustible> Precios { get; } = new List<PrecioCombustible>();

    public double Latitud => Ubicacion.Y;
    public double Longitud => Ubicacion.X;

    public static Point CrearUbicacion(double latitud, double longitud) =>
        new(longitud, latitud) { SRID = Srid };
}
