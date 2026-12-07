using System.Globalization;
using Microsoft.Extensions.Options;

namespace Carburo.Collector.Mitma;

/// <summary>Cliente HTTP de la API de precios de carburantes del Ministerio.</summary>
public sealed class MitmaClient(HttpClient http, IOptions<CollectorOptions> options, TimeProvider tiempo)
{
    /// <summary>Estaciones terrestres de la provincia con los precios actuales.</summary>
    public async Task<LoteMitma> ActualesAsync(CancellationToken ct)
    {
        var json = await http.GetStringAsync($"EstacionesTerrestres/FiltroProvincia/{options.Value.ProvinciaId}", ct);
        return MitmaParser.Parse(json, HoraPeninsular.Hoy(tiempo));
    }

    /// <summary>Precios de un día pasado (endpoint EstacionesTerrestresHist).</summary>
    public async Task<LoteMitma> HistoricoAsync(DateOnly fecha, CancellationToken ct)
    {
        var dia = fecha.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
        var json = await http.GetStringAsync($"EstacionesTerrestresHist/FiltroProvincia/{dia}/{options.Value.ProvinciaId}", ct);
        var lote = MitmaParser.Parse(json, fecha);
        // En los históricos manda la fecha pedida, no la de generación de la respuesta.
        return lote with { Fecha = fecha };
    }
}
