using System.ComponentModel.DataAnnotations;
using Carburo.Shared.Pagination;
using Microsoft.Extensions.Logging;

namespace Carburo.Logs.Dtos;

public sealed record LogEntryResponse(
    long Id,
    DateTimeOffset Timestamp,
    string Service,
    string Level,
    string? Category,
    string Message,
    string? Exception,
    string? CorrelationId,
    int? EventId,
    IReadOnlyDictionary<string, string?>? Properties);

public sealed record ResumenLogsDto(string Service, string Level, int Total);

/// <summary>Filtros de consulta de logs (solo admin).</summary>
public sealed class LogsQuery : PaginationQuery, IValidatableObject
{
    /// <summary>Servicio emisor (data-service, auth-service, collector, logs-service).</summary>
    [StringLength(64)]
    public string? Service { get; set; }

    /// <summary>Nivel mínimo: Trace, Debug, Information, Warning, Error o Critical.</summary>
    public LogLevel? MinLevel { get; set; }

    public DateTimeOffset? Desde { get; set; }
    public DateTimeOffset? Hasta { get; set; }

    /// <summary>Todas las entradas de una misma operación distribuida.</summary>
    [StringLength(64)]
    public string? CorrelationId { get; set; }

    /// <summary>Texto contenido en el mensaje.</summary>
    [StringLength(200)]
    public string? Q { get; set; }

    /// <summary>"-timestamp" (por defecto, más recientes primero) o "timestamp".</summary>
    [RegularExpression("^-?timestamp$", ErrorMessage = "sort admite 'timestamp' o '-timestamp'.")]
    public string? Sort { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Desde > Hasta)
            yield return new ValidationResult("desde no puede ser posterior a hasta.", [nameof(Desde)]);
    }
}

public sealed class ResumenQuery : IValidatableObject
{
    public DateTimeOffset? Desde { get; set; }
    public DateTimeOffset? Hasta { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Desde > Hasta)
            yield return new ValidationResult("desde no puede ser posterior a hasta.", [nameof(Desde)]);
    }
}
