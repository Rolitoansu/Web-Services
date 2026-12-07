namespace Carburo.Shared.Logging;

/// <summary>Configuración del envío de logs al servicio centralizado (sección "RemoteLogging").</summary>
public sealed class RemoteLoggingOptions
{
    public const string SectionName = "RemoteLogging";

    public bool Enabled { get; set; } = true;

    /// <summary>URL base de Carburo.Logs, p.ej. http://logs-service:8080.</summary>
    public string? Url { get; set; }

    /// <summary>API key con la que este servicio se identifica ante Carburo.Logs.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Nombre del servicio que firma los logs. Lo rellena AddCarburoDefaults.</summary>
    public string ServiceName { get; set; } = "unknown";

    public int BatchSize { get; set; } = 100;

    public TimeSpan FlushInterval { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>Capacidad de la cola en memoria. Si se llena se descartan logs: nunca se bloquea la app.</summary>
    public int QueueCapacity { get; set; } = 10_000;
}
