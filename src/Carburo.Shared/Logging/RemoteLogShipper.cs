using Carburo.Shared.Contracts;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Carburo.Shared.Logging;

/// <summary>
/// Proceso en segundo plano que vacía la cola por lotes (por tamaño o por tiempo)
/// y los entrega al <see cref="ILogBatchSink"/>. Si el envío falla, el lote se
/// descarta y se avisa por consola: los logs nunca tumban el servicio.
/// No usa ILogger a propósito, para no generar logs sobre el envío de logs.
/// </summary>
public sealed class RemoteLogShipper(RemoteLogQueue queue, ILogBatchSink sink, IOptions<RemoteLoggingOptions> options)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var opts = options.Value;
        var batch = new List<LogEntryDto>(opts.BatchSize);

        try
        {
            while (await queue.Reader.WaitToReadAsync(stoppingToken))
            {
                using var flushWindow = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                flushWindow.CancelAfter(opts.FlushInterval);

                try
                {
                    while (batch.Count < opts.BatchSize)
                    {
                        if (queue.Reader.TryRead(out var entry)) batch.Add(entry);
                        else if (!await queue.Reader.WaitToReadAsync(flushWindow.Token)) break;
                    }
                }
                catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
                {
                    // Se cumplió el intervalo de vaciado: enviamos lo que haya.
                }

                await FlushAsync(batch, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Apagado ordenado: enviamos lo pendiente.
            while (queue.Reader.TryRead(out var entry)) batch.Add(entry);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await FlushAsync(batch, timeout.Token);
        }
    }

    private async Task FlushAsync(List<LogEntryDto> batch, CancellationToken cancellationToken)
    {
        if (batch.Count == 0) return;
        try
        {
            await sink.WriteAsync(batch.ToArray(), cancellationToken);
        }
        catch (Exception ex)
        {
            await Console.Error.WriteLineAsync(
                $"[RemoteLogShipper] No se pudieron enviar {batch.Count} logs: {ex.GetType().Name}: {ex.Message}");
        }
        finally
        {
            batch.Clear();
        }
    }
}
