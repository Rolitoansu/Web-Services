using System.Text.RegularExpressions;

namespace Carburo.Data.Api.Domain;

/// <summary>
/// Interpreta el texto de horario del Ministerio para saber si una estación está abierta.
/// Portado de Carburo (EstacionDeServicio.isAbierto) con algunas mejoras: "24H" se aplica
/// por bloque de días (no globalmente), se aceptan listas de días con coma y bloques
/// separados por ";".
/// Ejemplos: "L-D: 24H", "L-V: 06:00-22:00; S: 07:00-15:00", "L-S: 07:00-14:00 y 16:00-21:00".
/// </summary>
public static partial class HorarioParser
{
    private static readonly DayOfWeek[] Semana =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    private const string Letras = "LMXJVSD";

    /// <summary>
    /// Devuelve true si está abierta en el instante local indicado (hora peninsular),
    /// false si está cerrada o null si el horario no se puede interpretar.
    /// </summary>
    public static bool? EstaAbierta(string? horario, DateTime ahoraLocal)
    {
        if (string.IsNullOrWhiteSpace(horario)) return null;

        var texto = horario.Trim().ToUpperInvariant();
        var bloques = Bloque().Matches(texto);
        if (bloques.Count == 0) return null;

        var hora = TimeOnly.FromDateTime(ahoraLocal);
        foreach (Match bloque in bloques)
        {
            var dias = ParseDias(bloque.Groups["dias"].Value);
            if (dias is null || !dias.Contains(ahoraLocal.DayOfWeek)) continue;

            var franjas = bloque.Groups["franjas"].Value.Trim();
            if (franjas.StartsWith("24H", StringComparison.Ordinal)) return true;

            foreach (Match franja in Franja().Matches(franjas))
            {
                var inicio = ParseHora(franja.Groups["ini"].Value);
                var fin = ParseHora(franja.Groups["fin"].Value);
                if (inicio is null || fin is null) continue;

                var abierta = fin > inicio
                    ? hora >= inicio && hora <= fin
                    : hora >= inicio || hora <= fin; // cruza la medianoche (p.ej. 22:00-06:00) o 00:00-00:00

                if (abierta) return true;
            }
        }

        return false;
    }

    private static HashSet<DayOfWeek>? ParseDias(string expresion)
    {
        var resultado = new HashSet<DayOfWeek>();
        foreach (var parte in expresion.Replace(" ", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var rango = parte.Split('-');
            if (rango.Length == 1 && Letras.Contains(rango[0]) && rango[0].Length == 1)
            {
                resultado.Add(Semana[Letras.IndexOf(rango[0], StringComparison.Ordinal)]);
            }
            else if (rango.Length == 2 && rango.All(r => r.Length == 1 && Letras.Contains(r)))
            {
                var desde = Letras.IndexOf(rango[0], StringComparison.Ordinal);
                var hasta = Letras.IndexOf(rango[1], StringComparison.Ordinal);
                for (var i = desde; ; i = (i + 1) % 7)
                {
                    resultado.Add(Semana[i]);
                    if (i == hasta) break;
                }
            }
            else
            {
                return null;
            }
        }

        return resultado.Count > 0 ? resultado : null;
    }

    private static TimeOnly? ParseHora(string valor)
    {
        var partes = valor.Split(':');
        if (partes.Length != 2 || !int.TryParse(partes[0], out var h) || !int.TryParse(partes[1], out var m)) return null;
        if (h == 24 && m == 0) return new TimeOnly(23, 59, 59);
        return h is >= 0 and < 24 && m is >= 0 and < 60 ? new TimeOnly(h, m) : null;
    }

    // "L-V: 06:00-22:00 Y 23:00-23:30" | "S, D: 24H". Las franjas llegan hasta el siguiente bloque.
    [GeneratedRegex(@"(?<dias>[LMXJVSD](?:\s*[-,]\s*[LMXJVSD])*)\s*:\s*(?<franjas>24H|\d{1,2}:\d{2}\s*-\s*\d{1,2}:\d{2}(?:\s*(?:Y|,)\s*\d{1,2}:\d{2}\s*-\s*\d{1,2}:\d{2})*)")]
    private static partial Regex Bloque();

    [GeneratedRegex(@"(?<ini>\d{1,2}:\d{2})\s*-\s*(?<fin>\d{1,2}:\d{2})")]
    private static partial Regex Franja();
}
