using Carburo.Shared.Correlation;
using Microsoft.Extensions.Options;

namespace Carburo.Collector;

/// <summary>
/// Ejecuta la recolección periódicamente. Si una pasada falla (Ministerio caído, Data
/// no disponible…) reintenta antes del siguiente intervalo. Cada pasada tiene su propio
/// id de correlación, que viaja a Data por gRPC y aparece en los logs de ambos servicios.
/// </summary>
public sealed class CollectorWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<CollectorOptions> options,
    TimeProvider tiempo,
    ILogger<CollectorWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var opts = options.Value;
        logger.LogInformation("Collector iniciado: provincia {Provincia}, cada {Intervalo}", opts.ProvinciaId, opts.Intervalo);

        var historicoPendiente = true;
        while (!stoppingToken.IsCancellationRequested)
        {
            CorrelationId.Current = CorrelationId.New();
            TimeSpan espera;
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var recoleccion = scope.ServiceProvider.GetRequiredService<RecoleccionService>();
                await recoleccion.EjecutarAsync(historicoPendiente, stoppingToken);

                historicoPendiente = false;
                espera = opts.Intervalo;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Fallo en la recolección; se reintentará en {Espera}", opts.EsperaTrasError);
                espera = opts.EsperaTrasError;
            }

            await Task.Delay(espera, tiempo, stoppingToken).ContinueWith(_ => { }, CancellationToken.None);
        }
    }
}
