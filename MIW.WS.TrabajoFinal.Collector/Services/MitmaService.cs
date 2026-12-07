using System.Globalization;
using MIW.WS.TrabajoFinal.Collector.Grpc;
using Newtonsoft.Json.Linq;
using RestSharp;

namespace MIW.WS.TrabajoFinal.Collector.Services
{
    /// <summary>
    /// Descarga las estaciones de la API REST de precios de carburantes del Ministerio
    /// (ApplicationSettings:MitmaEndPoint) y las convierte al mensaje gRPC.
    /// </summary>
    public class MitmaService
    {
        /// <summary>Campo "Precio …" del Ministerio → código de combustible del Api.</summary>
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

        public async Task<UpsertEstacionesRequest> GetEstacionesAsync(CancellationToken cancellationToken)
        {
            var provincia = _configuration.GetValue<string>("ApplicationSettings:ProvinciaId") ?? "33";
            var restClient = new RestClient(new RestClientOptions(_configuration.GetValue<string>("ApplicationSettings:MitmaEndPoint")!)
            {
                Timeout = TimeSpan.FromSeconds(60)
            });
            var response = await restClient.ExecuteAsync(new RestRequest($"EstacionesTerrestres/FiltroProvincia/{provincia}"), cancellationToken);
            if (!response.IsSuccessful || response.Content is null)
                throw new HttpRequestException($"El Ministerio respondió {(int)response.StatusCode}: {response.ErrorMessage}");

            return Parse(response.Content);
        }

        public static UpsertEstacionesRequest Parse(string json)
        {
            var root = JObject.Parse(json);
            var fecha = DateTime.ParseExact(((string?)root["Fecha"] ?? "").Split(' ')[0], "dd/MM/yyyy", CultureInfo.InvariantCulture);
            var request = new UpsertEstacionesRequest { Fecha = fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) };

            foreach (var e in root["ListaEESSPrecio"]?.Children<JObject>() ?? Enumerable.Empty<JObject>())
            {
                if (!int.TryParse((string?)e["IDEESS"], out var extCode) || !int.TryParse((string?)e["IDMunicipio"], out var municipioId))
                    continue;

                var estacion = new EstacionMsg
                {
                    ExtCode = extCode,
                    Rotulo = (string?)e["Rótulo"] ?? "",
                    Horario = (string?)e["Horario"] ?? "",
                    Direccion = (string?)e["Dirección"] ?? "",
                    Localidad = (string?)e["Localidad"] ?? "",
                    CodigoPostal = (string?)e["C.P."] ?? "",
                    MunicipioId = municipioId,
                    MunicipioNombre = (string?)e["Municipio"] ?? "",
                    Latitud = (double)(Numero((string?)e["Latitud"]) ?? 0),
                    Longitud = (double)(Numero((string?)e["Longitud (WGS84)"]) ?? 0),
                    Margen = (string?)e["Margen"] ?? "",
                    Remision = (string?)e["Remisión"] ?? "",
                    TipoVenta = (string?)e["Tipo Venta"] ?? ""
                };

                foreach (var (campo, codigo) in CamposPrecio)
                {
                    if (Numero((string?)e[campo]) is decimal precio && precio > 0)
                        estacion.Precios.Add(new PrecioMsg { CombustibleCodigo = codigo, Precio = (double)precio });
                }

                request.Estaciones.Add(estacion);
            }

            return request;
        }

        /// <summary>El Ministerio usa coma decimal ("1,459") y cadena vacía si no hay dato.</summary>
        private static decimal? Numero(string? texto) =>
            decimal.TryParse(texto, NumberStyles.Number, Es, out var valor) ? valor : null;
    }
}
