namespace Carburo.Collector;

/// <summary>Configuración del recolector (sección "Collector").</summary>
public sealed class CollectorOptions
{
    public const string SectionName = "Collector";

    /// <summary>API REST de precios de carburantes del Ministerio.</summary>
    public string MitmaBaseUrl { get; set; } =
        "https://sedeaplicaciones.minetur.gob.es/ServiciosRESTCarburantes/PreciosCarburantes/";

    /// <summary>IDProvincia del Ministerio. 33 = Asturias.</summary>
    public string ProvinciaId { get; set; } = "33";

    /// <summary>Cada cuánto se descargan los precios actuales.</summary>
    public TimeSpan Intervalo { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>Espera antes de reintentar si una ejecución falla (Ministerio o Data caídos).</summary>
    public TimeSpan EsperaTrasError { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>Días hacia atrás a rellenar con el histórico si faltan en Data (0 = desactivado).</summary>
    public int DiasHistorico { get; set; } = 7;

    /// <summary>Endpoint gRPC (HTTP/2) de Carburo.Data.Api.</summary>
    public string DataGrpcUrl { get; set; } = "http://localhost:5102";

    /// <summary>API key con la que el Collector se identifica ante Data.</summary>
    public string DataApiKey { get; set; } = "";
}
