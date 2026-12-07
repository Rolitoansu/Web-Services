using Carburo.Shared.Contracts;
using Carburo.Shared.Correlation;
using Microsoft.Extensions.Logging;

namespace Carburo.Shared.Logging;

internal sealed class RemoteLogger(string category, string serviceName, RemoteLogQueue queue) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    // El filtrado por nivel/categoría lo hace la infraestructura de logging (sección Logging:Remote).
    public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel)) return;

        Dictionary<string, string?>? properties = null;
        if (state is IReadOnlyList<KeyValuePair<string, object?>> values)
        {
            foreach (var (key, value) in values)
            {
                if (key == "{OriginalFormat}") continue;
                properties ??= new Dictionary<string, string?>();
                properties[key] = value?.ToString();
            }
        }

        queue.TryEnqueue(new LogEntryDto
        {
            Timestamp = DateTimeOffset.UtcNow,
            Service = serviceName,
            Level = logLevel.ToString(),
            Category = category,
            Message = formatter(state, exception),
            Exception = exception?.ToString(),
            CorrelationId = CorrelationId.Current,
            EventId = eventId.Id == 0 ? null : eventId.Id,
            Properties = properties
        });
    }
}
