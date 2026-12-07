using System.Globalization;
using Newtonsoft.Json.Linq;
using RestSharp;

namespace MIW.WS.TrabajoFinal.Api.Services
{
    public record MitmaPrecio(string CombustibleCodigo, decimal Precio);

    public record MitmaEstacion(int ExtCode, string Rotulo, string Horario, string Direccion, string Localidad,
        string CodigoPostal, int MunicipioId, string MunicipioNombre, double Latitud, double Longitud,
        string Margen, string Remision, string TipoVenta, List<MitmaPrecio> Precios);

    public record MitmaDatos(DateOnly Fecha, List<MitmaEstacion> Estaciones);

    /// <summary>
    /// Lee las estaciones de la API REST de precios de carburantes del Ministerio
    /// (ApplicationSettings:MitmaEndPoint, provincia ApplicationSettings:ProvinciaId).
    /// </summary>
    public class MitmaService
    {
        /// <summary>Campo "Precio …" del Ministerio → código de combustible.</summary>
        private static readonly Dictionary<string, string> CamposPrecio = new()
        {
            ["Precio Gasolina 95 E5"] = "G95E5",
            ["Precio Gasolina 95 E10"] = "G95E10",
            ["Precio Gasolina 95 E5 Premium"] = "G95E5P",
            ["Precio Gasolina 98 E5"] = "G98E5",
            ["Precio Gasolina 98 E10"] = "G98E10",
            ["Precio Gasoleo A"] = "GOA",
            ["Precio Gasoleo Premium"] = "GOAP",
            ["Precio Gasoleo B"] = "GOB",
            ["Precio Gases licuados del petróleo"] = "GLP",
            ["Precio Gas Natural Comprimido"] = "GNC",
            ["Precio Gas Natural Licuado"] = "GNL",
            ["Precio Hidrogeno"] = "H2",
            ["Precio Adblue"] = "ADBLUE",
            ["Precio Diésel Renovable"] = "DREN",
            ["Precio Gasolina Renovable"] = "GREN"
        };

        private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-ES");
        private readonly IConfiguration _configuration;

        public MitmaService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<MitmaDatos> DescargarAsync(CancellationToken cancellationToken)
        {
            var provincia = _configuration.GetValue<string>("ApplicationSettings:ProvinciaId") ?? "33";
            var restClient = new RestClient(new RestClientOptions(_configuration.GetValue<string>("ApplicationSettings:MitmaEndPoint")!)
            {
                Timeout = TimeSpan.FromSeconds(60)
            });
            var response = await restClient.ExecuteAsync(new RestRequest($"EstacionesTerrestres/FiltroProvincia/{provincia}"), cancellationToken);
            if (!response.IsSuccessful || response.Content is null)
                throw new HttpRequestException($"El Ministerio respondió {(int)response.StatusCode} {response.ErrorMessage}".Trim());

            return Parse(response.Content);
        }

        /// <summary>
        /// Interpreta la respuesta del Ministerio. Los números llevan coma decimal ("1,459")
        /// y los precios vacíos significan que la estación no vende ese combustible.
        /// </summary>
        public static MitmaDatos Parse(string json)
        {
            var root = JObject.Parse(json);
            var resultado = (string?)root["ResultadoConsulta"];
            if (resultado is not null && resultado != "OK")
                throw new InvalidOperationException($"El Ministerio respondió ResultadoConsulta={resultado}");

            var fecha = DateOnly.ParseExact(((string?)root["Fecha"] ?? "").Split(' ')[0], "dd/MM/yyyy", CultureInfo.InvariantCulture);
            var estaciones = new List<MitmaEstacion>();

            foreach (var e in root["ListaEESSPrecio"]?.Children<JObject>() ?? Enumerable.Empty<JObject>())
            {
                if (!int.TryParse((string?)e["IDEESS"], out var extCode) || !int.TryParse((string?)e["IDMunicipio"], out var municipioId))
                    continue;

                var precios = CamposPrecio
                    .Select(c => (c.Value, Precio: Numero((string?)e[c.Key])))
                    .Where(p => p.Precio > 0)
                    .Select(p => new MitmaPrecio(p.Value, p.Precio!.Value))
                    .ToList();

                estaciones.Add(new MitmaEstacion(extCode,
                    (string?)e["Rótulo"] ?? "", (string?)e["Horario"] ?? "", (string?)e["Dirección"] ?? "",
                    (string?)e["Localidad"] ?? "", (string?)e["C.P."] ?? "",
                    municipioId, (string?)e["Municipio"] ?? "",
                    (double)(Numero((string?)e["Latitud"]) ?? 0), (double)(Numero((string?)e["Longitud (WGS84)"]) ?? 0),
                    (string?)e["Margen"] ?? "", (string?)e["Remisión"] ?? "", (string?)e["Tipo Venta"] ?? "",
                    precios));
            }

            return new MitmaDatos(fecha, estaciones);
        }

        private static decimal? Numero(string? texto) =>
            decimal.TryParse(texto, NumberStyles.Number, Es, out var valor) ? valor : null;
    }
}
