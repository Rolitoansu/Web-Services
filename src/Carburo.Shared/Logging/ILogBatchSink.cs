using Carburo.Shared.Contracts;

namespace Carburo.Shared.Logging;

/// <summary>Destino de los lotes de logs. Por defecto HTTP; Carburo.Logs lo sustituye por su BD.</summary>
public interface ILogBatchSink
{
    Task WriteAsync(IReadOnlyList<LogEntryDto> batch, CancellationToken cancellationToken);
}
