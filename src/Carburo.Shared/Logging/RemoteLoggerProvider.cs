using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Carburo.Shared.Logging;

/// <summary>
/// Proveedor de logging que encola cada entrada para enviarla a Carburo.Logs.
/// Alias "Remote": se configura con la sección <c>Logging:Remote:LogLevel</c>.
/// </summary>
[ProviderAlias("Remote")]
public sealed class RemoteLoggerProvider(RemoteLogQueue queue, IOptions<RemoteLoggingOptions> options) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) =>
        new RemoteLogger(categoryName, options.Value.ServiceName, queue);

    public void Dispose() { }
}
