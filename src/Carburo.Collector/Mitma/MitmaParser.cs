using System.Globalization;
using System.Text.Json;
using Carburo.Contracts.Ingesta.V1;

namespace Carburo.Collector.Mitma;

public sealed record LoteMitma(DateOnly Fecha, IReadOnlyList<Estacion> Estaciones, IReadOnlyCollection<string> CamposDesconocidos);

/// <summary>
/// Convierte la respuesta JSON del Ministerio al contrato gRPC. Los nombres de campo son los
/// del servicio PreciosCarburantes (los mismos que usa la librería fuel-station-http-library
/// de CarburoApp). Los números llegan como texto con coma decimal ("1,459") y vacío = sin dato.
/// </summary>
public static class MitmaParser
{
    /// <summary>Campo "Precio …" del Ministerio → código de combustible en Carburo.Data.</summary>
    public static readonly IReadOnlyDictionary<string, string> CamposPrecio = new Dictionary<string, string>
    {
        ["Precio Gasolina 95 E5"] = "G95E5",
        ["Precio Gasolina 95 E10"] = "G95E10",
        ["Precio Gasolina 95 E5 Premium"] = "G95E5P",
        ["Precio Gasolina 95 E25"] = "G95E25",
        ["Precio Gasolina 95 E85"] = "G95E85",
        ["Precio Gasolina 98 E5"] = "G98E5",
        ["Precio Gasolina 98 E10"] = "G98E10",
        ["Precio Gasolina Renovable"] = "GREN",
        ["Precio Gasoleo A"] = "GOA",
        ["Precio Gasoleo Premium"] = "GOAP",
        ["Precio Gasoleo B"] = "GOB",
        ["Precio Diésel Renovable"] = "DREN",
        ["Precio Biodiesel"] = "BIOD",
        ["Precio Bioetanol"] = "BIOE",
        ["Precio Gases licuados del petróleo"] = "GLP",
        ["Precio Gas Natural Comprimido"] = "GNC",
        ["Precio Gas Natural Licuado"] = "GNL",
        ["Precio Biogas Natural Comprimido"] = "BGNC",
        ["Precio Biogas Natural Licuado"] = "BGNL",
        ["Precio Hidrogeno"] = "H2",
        ["Precio Adblue"] = "ADBLUE",
        ["Precio Amoniaco"] = "NH3",
        ["Precio Metanol"] = "MET"
    };

    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");

    /// <param name="json">Cuerpo de la respuesta.</param>
    /// <param name="fechaPorDefecto">Fecha a usar si la respuesta no la trae (históricos).</param>
    public static LoteMitma Parse(string json, DateOnly fechaPorDefecto)
    {
        using var doc = JsonDocument.Parse(json);
        var raiz = doc.RootElement;

        var resultado = Texto(raiz, "ResultadoConsulta");
        if (!string.IsNullOrEmpty(resultado) && !resultado.Equals("OK", StringComparison.OrdinalIgnoreCase))
            throw new MitmaException($"El Ministerio respondió ResultadoConsulta='{resultado}'.");

        var fecha = ParseFecha(Texto(raiz, "Fecha")) ?? fechaPorDefecto;
        var estaciones = new List<Estacion>();
        var desconocidos = new HashSet<string>();

        if (raiz.TryGetProperty("ListaEESSPrecio", out var lista) && lista.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in lista.EnumerateArray())
            {
                var estacion = ParseEstacion(item, desconocidos);
                if (estacion is not null) estaciones.Add(estacion);
            }
        }

        return new LoteMitma(fecha, estaciones, desconocidos);
    }

    private static Estacion? ParseEstacion(JsonElement e, HashSet<string> desconocidos)
    {
        if (!int.TryParse(Texto(e, "IDEESS"), out var extCode)) return null;
        if (!int.TryParse(Texto(e, "IDMunicipio"), out var municipioId)) return null;
        var lat = Numero(Texto(e, "Latitud"));
        var lon = Numero(Texto(e, "Longitud (WGS84)"));
        if (lat is null || lon is null) return null;

        var estacion = new Estacion
        {
            ExtCode = extCode,
            Rotulo = Texto(e, "Rótulo") ?? "",
            Horario = Texto(e, "Horario") ?? "",
            Direccion = Texto(e, "Dirección") ?? "",
            Localidad = Texto(e, "Localidad") ?? "",
            CodigoPostal = Texto(e, "C.P.") ?? "",
            MunicipioId = municipioId,
            MunicipioNombre = Texto(e, "Municipio") ?? "",
            Latitud = (double)lat.Value,
            Longitud = (double)lon.Value,
            Margen = Texto(e, "Margen") ?? "N",
            Remision = Texto(e, "Remisión") ?? "dm",
            TipoVenta = Texto(e, "Tipo Venta") ?? "P",
            PorcentajeBioetanol = (double)(Numero(Texto(e, "% BioEtanol")) ?? 0),
            PorcentajeEsterMetilico = (double)(Numero(Texto(e, "% Éster metílico")) ?? 0)
        };

        foreach (var propiedad in e.EnumerateObject())
        {
            if (!propiedad.Name.StartsWith("Precio ", StringComparison.Ordinal)) continue;
            if (Numero(propiedad.Value.ValueKind == JsonValueKind.String ? propiedad.Value.GetString() : null) is not { } precio
                || precio <= 0) continue;

            if (CamposPrecio.TryGetValue(propiedad.Name, out var codigo))
                estacion.Precios.Add(new CombustiblePrecio { CombustibleCodigo = codigo, Precio = (double)precio });
            else
                desconocidos.Add(propiedad.Name);
        }

        return estacion;
    }

    internal static decimal? Numero(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        return decimal.TryParse(texto.Trim(), NumberStyles.Number, Es, out var valor) ? valor : null;
    }

    internal static DateOnly? ParseFecha(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        var soloFecha = texto.Split(' ')[0];
        return DateOnly.TryParseExact(soloFecha, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f)
            ? f
            : null;
    }

    private static string? Texto(JsonElement e, string nombre) =>
        e.TryGetProperty(nombre, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()?.Trim() : null;
}

public sealed class MitmaException(string message) : Exception(message);
