namespace Carburo.Logs.Services;

/// <summary>Borra periódicamente los logs más antiguos que <c>Logs:RetentionDays</c>.</summary>
public sealed class RetencionLogsService(IServiceScopeFactory scopeFactory, IConfiguration config, TimeProvider tiempo,
    ILogger<RetencionLogsService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var dias = config.GetValue("Logs:RetentionDays", 30);
        using var timer = new PeriodicTimer(TimeSpan.FromHours(6), tiempo);
        do
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var logs = scope.ServiceProvider.GetRequiredService<LogsService>();
                var borrados = await logs.PurgarAsync(tiempo.GetUtcNow().AddDays(-dias), stoppingToken);
                if (borrados > 0) logger.LogInformation("Retención: {Borrados} logs de más de {Dias} días eliminados", borrados, dias);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning("No se pudo aplicar la retención de logs: {Error}", ex.Message);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
