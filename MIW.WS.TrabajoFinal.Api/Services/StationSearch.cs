using System.Globalization;
using System.Text;
using MIW.WS.TrabajoFinal.Api.Model;

namespace MIW.WS.TrabajoFinal.Api.Services;

public static class StationSearch
{
    public static IQueryable<EstacionDeServicio> Search(this IQueryable<EstacionDeServicio> stations, string? search)
    {
        if (string.IsNullOrWhiteSpace(search)) return stations;

        // Cada palabra puede aparecer en un campo distinto: «repsol oviedo» también es una búsqueda válida.
        var terms = Normalize(search).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Distinct();
        foreach (var term in terms)
        {
            // SQLite distingue mayúsculas en Contains y no convierte las vocales acentuadas con lower().
            // Replace se traduce a SQL en ambos proveedores; el filtro se aplica antes de paginar.
            stations = stations.Where(station =>
                (station.Rotulo + " " + station.Direccion + " " + station.Localidad + " " +
                 station.Municipio.Nombre + " " + station.CodigoPostal)
                .ToLower()
                .Replace("Á", "a").Replace("á", "a")
                .Replace("É", "e").Replace("é", "e")
                .Replace("Í", "i").Replace("í", "i")
                .Replace("Ó", "o").Replace("ó", "o")
                .Replace("Ú", "u").Replace("ú", "u")
                .Replace("Ü", "u").Replace("ü", "u")
                .Replace("Ñ", "n").Replace("ñ", "n")
                .Contains(term));
        }

        return stations;
    }

    private static string Normalize(string value)
    {
        var letters = value.Normalize(NormalizationForm.FormD)
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark);
        return new string(letters.ToArray()).ToLowerInvariant();
    }
}
