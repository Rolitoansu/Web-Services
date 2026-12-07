using Carburo.Logs.Infrastructure;
using Carburo.Shared.Contracts;
using Carburo.Shared.Logging;

namespace Carburo.Logs.Services;

/// <summary>
/// El servicio de logs guarda sus propios logs directamente en su BD
/// en lugar de enviárselos a sí mismo por HTTP.
/// </summary>
public sealed class DbLogBatchSink(IServiceScopeFactory scopeFactory, TimeProvider tiempo) : ILogBatchSink
{
    public async Task WriteAsync(IReadOnlyList<LogEntryDto> batch, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<LogsDbContext>();
        var ahora = tiempo.GetUtcNow();
        db.Logs.AddRange(batch.Select(dto => LogsService.AEntidad(dto, dto.Service, ahora)));
        await db.SaveChangesAsync(cancellationToken);
    }
}
