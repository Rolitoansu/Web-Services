using Newtonsoft.Json;
using RestSharp;
using System.Dynamic;

namespace MIW.WS.TrabajoFinal.Api.Services
{
    /// <summary>
    /// Envía logs al servicio de Logging (POST ApplicationSettings:LoggingEndPoint).
    /// Si el servicio de logs no responde, el error se ignora: nunca debe tumbar la petición.
    /// </summary>
    public class LoggingService
    {
        private static IConfiguration _configuration = null!;

        public static void Initialize(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private const string ServiceName = "MIW.WS.TrabajoFinal.Api";

        private static Task<RestResponse> PostLog(HttpRequest httpRequest, string message, LogLevel level) =>
            PostLog(string.Format(@"{0}://{1}{2}", httpRequest.Scheme, httpRequest.Host, httpRequest.PathBase.Value),
                httpRequest.Path.Value + httpRequest.QueryString.Value, httpRequest.Method, message, level);

        private static async Task<RestResponse> PostLog(string service, string resource, string method, string message, LogLevel level)
        {
            if (!_configuration.GetValue<bool>("ApplicationSettings:EnableLogging"))
                return new RestResponse();

            try
            {
                var options = new RestClientOptions(_configuration.GetValue<string>("ApplicationSettings:LoggingEndPoint") ?? throw new ArgumentNullException("Mandatory parameter", "ApplicationSettings:LoggingEndPoint"));
                options.RemoteCertificateValidationCallback = (sender, certificate, chain, sslPolicyErrors) => true;
                options.Timeout = TimeSpan.FromSeconds(3);
                var restClient = new RestClient(options);
                var request = new RestRequest("", Method.Post);
                request.AddHeader("X-Api-Key", _configuration.GetValue<string>("ApplicationSettings:LoggingApiKey") ?? string.Empty);
                ExpandoObject jsonData = new ExpandoObject();
                jsonData.TryAdd("Service", service);
                jsonData.TryAdd("Resource", resource);
                jsonData.TryAdd("Method", method);
                jsonData.TryAdd("Message", message);
                jsonData.TryAdd("Level", level.ToString());
                request.AddJsonBody(JsonConvert.SerializeObject(jsonData));
                return await restClient.ExecuteAsync(request);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"No se pudo enviar el log: {ex.Message}");
                return new RestResponse();
            }
        }

        public static Task<RestResponse> LogInfo(HttpRequest httpRequest, string message = "Information message")
        {
            return PostLog(httpRequest, message, LogLevel.Information);
        }

        public static Task<RestResponse> LogWarning(HttpRequest httpRequest, string message = "Warning message")
        {
            return PostLog(httpRequest, message, LogLevel.Warning);
        }

        public static Task<RestResponse> LogError(HttpRequest httpRequest, string message = "Error message")
        {
            return PostLog(httpRequest, message, LogLevel.Error);
        }

        // Variantes para tareas en segundo plano (sin petición HTTP), p.ej. la carga inicial de datos.
        public static Task<RestResponse> LogInfo(string task, string message) => PostLog(ServiceName, task, "TASK", message, LogLevel.Information);

        public static Task<RestResponse> LogWarning(string task, string message) => PostLog(ServiceName, task, "TASK", message, LogLevel.Warning);

        public static Task<RestResponse> LogError(string task, string message) => PostLog(ServiceName, task, "TASK", message, LogLevel.Error);
    }
}
