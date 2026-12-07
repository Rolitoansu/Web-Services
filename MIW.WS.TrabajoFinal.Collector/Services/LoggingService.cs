using Newtonsoft.Json;
using RestSharp;
using System.Dynamic;

namespace MIW.WS.TrabajoFinal.Collector.Services
{
    /// <summary>
    /// Envía logs al servicio de Logging (POST ApplicationSettings:LoggingEndPoint).
    /// Versión para el worker: no hay petición HTTP, así que se indica la tarea que genera el log.
    /// </summary>
    public class LoggingService
    {
        private const string ServiceName = "MIW.WS.TrabajoFinal.Collector";
        private static IConfiguration _configuration = null!;

        public static void Initialize(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private static async Task<RestResponse> PostLog(string resource, string message, LogLevel level)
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
                ExpandoObject jsonData = new ExpandoObject();
                jsonData.TryAdd("Service", ServiceName);
                jsonData.TryAdd("Resource", resource);
                jsonData.TryAdd("Method", "JOB");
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

        public static Task<RestResponse> LogInfo(string resource, string message) => PostLog(resource, message, LogLevel.Information);

        public static Task<RestResponse> LogWarning(string resource, string message) => PostLog(resource, message, LogLevel.Warning);

        public static Task<RestResponse> LogError(string resource, string message) => PostLog(resource, message, LogLevel.Error);
    }
}
