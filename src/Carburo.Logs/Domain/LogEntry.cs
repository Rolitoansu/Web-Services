namespace Carburo.Logs.Domain;

/// <summary>Entrada de log centralizada de cualquier microservicio.</summary>
public class LogEntry
{
    public long Id { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    public DateTimeOffset RecibidoEn { get; set; }
    public required string Service { get; set; }
    public required string Level { get; set; }

    /// <summary>Valor numérico del nivel (0 = Trace … 5 = Critical) para filtrar por "nivel mínimo".</summary>
    public int LevelValue { get; set; }

    public string? Category { get; set; }
    public required string Message { get; set; }
    public string? Exception { get; set; }
    public string? CorrelationId { get; set; }
    public int? EventId { get; set; }

    /// <summary>Propiedades estructuradas del log serializadas en JSON.</summary>
    public string? PropertiesJson { get; set; }
}
