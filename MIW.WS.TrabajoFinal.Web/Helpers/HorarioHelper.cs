using System.Text.RegularExpressions;

namespace MIW.WS.TrabajoFinal.Web.Helpers
{
    /// <summary>
    /// Interpreta el horario del Ministerio para saber si una estación está abierta ahora
    /// (adaptado de EstacionDeServicio.isAbierto() de Carburo).
    /// Ejemplos: "L-D: 24H", "L-V: 06:00-22:00; S: 07:00-15:00", "L-S: 07:00-14:00 y 16:00-21:00".
    /// </summary>
    public static partial class HorarioHelper
    {
        private const string Letras = "LMXJVSD";
        private static readonly DayOfWeek[] Semana =
        [
            DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
            DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
        ];

        private static readonly TimeZoneInfo Zona = BuscarZona();

        /// <summary>true/false si se puede interpretar el horario; null si no.</summary>
        public static bool? EstaAbierta(string? horario) => EstaAbierta(horario, TimeZoneInfo.ConvertTime(DateTime.UtcNow, Zona));

        public static bool? EstaAbierta(string? horario, DateTime ahora)
        {
            if (string.IsNullOrWhiteSpace(horario)) return null;
            var bloques = Bloque().Matches(horario.Trim().ToUpperInvariant());
            if (bloques.Count == 0) return null;

            var hora = TimeOnly.FromDateTime(ahora);
            foreach (Match bloque in bloques)
            {
                var dias = Dias(bloque.Groups["dias"].Value);
                if (dias is null || !dias.Contains(ahora.DayOfWeek)) continue;

                var franjas = bloque.Groups["franjas"].Value;
                if (franjas.StartsWith("24H")) return true;

                foreach (Match f in Franja().Matches(franjas))
                {
                    if (!TimeOnly.TryParse(f.Groups["ini"].Value, out var ini)) continue;
                    var finTexto = f.Groups["fin"].Value;
                    var fin = finTexto == "24:00" ? new TimeOnly(23, 59, 59) : TimeOnly.TryParse(finTexto, out var t) ? t : ini;
                    var abierta = fin > ini ? hora >= ini && hora <= fin : hora >= ini || hora <= fin;
                    if (abierta) return true;
                }
            }
            return false;
        }

        private static HashSet<DayOfWeek>? Dias(string expresion)
        {
            var dias = new HashSet<DayOfWeek>();
            foreach (var parte in expresion.Replace(" ", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                var rango = parte.Split('-');
                if (rango.Any(r => r.Length != 1 || !Letras.Contains(r))) return null;
                var desde = Letras.IndexOf(rango[0], StringComparison.Ordinal);
                var hasta = Letras.IndexOf(rango[^1], StringComparison.Ordinal);
                for (var i = desde; ; i = (i + 1) % 7)
                {
                    dias.Add(Semana[i]);
                    if (i == hasta) break;
                }
            }
            return dias.Count > 0 ? dias : null;
        }

        private static TimeZoneInfo BuscarZona()
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"); }
            catch (TimeZoneNotFoundException) { return TimeZoneInfo.Utc; }
        }

        [GeneratedRegex(@"(?<dias>[LMXJVSD](?:\s*[-,]\s*[LMXJVSD])*)\s*:\s*(?<franjas>24H|\d{1,2}:\d{2}\s*-\s*\d{1,2}:\d{2}(?:\s*(?:Y|,)\s*\d{1,2}:\d{2}\s*-\s*\d{1,2}:\d{2})*)")]
        private static partial Regex Bloque();

        [GeneratedRegex(@"(?<ini>\d{1,2}:\d{2})\s*-\s*(?<fin>\d{1,2}:\d{2})")]
        private static partial Regex Franja();
    }
}
