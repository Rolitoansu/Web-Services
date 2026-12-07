using System.ComponentModel.DataAnnotations;

namespace Carburo.Shared.Contracts;

/// <summary>
/// Contrato de una entrada de log tal y como viaja hacia Carburo.Logs
/// (cuerpo de <c>POST /api/v1/logs</c>, que acepta un array de estas entradas).
/// </summary>
public sealed record LogEntryDto
{
    [Required]
    public DateTimeOffset Timestamp { get; init; }

    [Required, MaxLength(64)]
    public string Service { get; init; } = "";

    /// <summary>Trace, Debug, Information, Warning, Error o Critical.</summary>
    [Required, MaxLength(16)]
    public string Level { get; init; } = "";

    [MaxLength(256)]
    public string? Category { get; init; }

    [Required, MaxLength(8000)]
    public string Message { get; init; } = "";

    public string? Exception { get; init; }

    [MaxLength(64)]
    public string? CorrelationId { get; init; }

    public int? EventId { get; init; }

    public Dictionary<string, string?>? Properties { get; init; }
}
