using System.Globalization;
using Carburo.Collector.Mitma;
using Carburo.Contracts.Ingesta.V1;
using Microsoft.Extensions.Options;

namespace Carburo.Collector;

/// <summary>Una pasada completa: rellena históricos que falten y envía los precios actuales a Data por gRPC.</summary>
public sealed class RecoleccionService(
    MitmaClient mitma,
    IngestaEstaciones.IngestaEstacionesClient data,
    IOptions<CollectorOptions> options,
    TimeProvider tiempo,
    ILogger<RecoleccionService> logger)
{
    public async Task EjecutarAsync(bool rellenarHistorico, CancellationToken ct)
    {
        if (rellenarHistorico && options.Value.DiasHistorico > 0)
            await RellenarHistoricoAsync(ct);

        var lote = await mitma.ActualesAsync(ct);
        await EnviarAsync(lote, ct);
    }

    private async Task RellenarHistoricoAsync(CancellationToken ct)
    {
        var estado = await data.GetEstadoIngestaAsync(new GetEstadoIngestaRequest(), cancellationToken: ct);
        var hoy = HoraPeninsular.Hoy(tiempo);
        var desde = hoy.AddDays(-options.Value.DiasHistorico);

        if (DateOnly.TryParseExact(estado.UltimaFechaPrecios, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var ultima) && ultima.AddDays(1) > desde)
            desde = ultima.AddDays(1);

        for (var dia = desde; dia < hoy; dia = dia.AddDays(1))
        {
            try
            {
                var lote = await mitma.HistoricoAsync(dia, ct);
                await EnviarAsync(lote, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Un día que falle no impide seguir con el resto ni con los precios actuales.
                logger.LogWarning("No se pudo rellenar el histórico del {Fecha}: {Error}", dia, ex.Message);
            }
        }
    }

    private async Task EnviarAsync(LoteMitma lote, CancellationToken ct)
    {
        if (lote.CamposDesconocidos.Count > 0)
            logger.LogWarning("El Ministerio publica combustibles no mapeados: {Campos}", string.Join(", ", lote.CamposDesconocidos));

        if (lote.Estaciones.Count == 0)
        {
            logger.LogWarning("El Ministerio no devolvió estaciones para el {Fecha}", lote.Fecha);
            return;
        }

        var request = new UpsertEstacionesRequest { Fecha = lote.Fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) };
        request.Estaciones.AddRange(lote.Estaciones);

        var respuesta = await data.UpsertEstacionesAsync(request, cancellationToken: ct);
        logger.LogInformation(
            "Lote {Fecha} enviado a Data: {Recibidas} estaciones ({Creadas} nuevas, {Actualizadas} actualizadas), {Precios} precios guardados",
            request.Fecha, respuesta.EstacionesRecibidas, respuesta.EstacionesCreadas, respuesta.EstacionesActualizadas,
            respuesta.PreciosGuardados);
    }
}
