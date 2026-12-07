using MIW.WS.TrabajoFinal.Web.Models;
using RestSharp;
using RestSharp.Authenticators;
using System.Text.Json;

namespace MIW.WS.TrabajoFinal.Web.Services
{
    /// <summary>
    /// Base de los servicios que consumen el Api REST (ApplicationSettings:APIEndPoint).
    /// Si el usuario ha iniciado sesión, envía su token JWT (claim "AccessToken" de la cookie).
    /// </summary>
    public abstract class APIService
    {
        protected readonly RestClient _restClient;

        protected APIService(IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
        {
            var accessToken = httpContextAccessor.HttpContext?.User.Claims.FirstOrDefault(c => c.Type == "AccessToken");
            var options = new RestClientOptions(configuration.GetValue<string>("ApplicationSettings:APIEndPoint")
                                                ?? throw new ArgumentNullException("Mandatory parameter", "ApplicationSettings:APIEndPoint"));
            options.RemoteCertificateValidationCallback = (sender, certificate, chain, sslPolicyErrors) => true;
            if (accessToken != null)
                options.Authenticator = new JwtAuthenticator(accessToken.Value);
            _restClient = new RestClient(options);
        }

        protected async Task<T> GetAsync<T>(string resource, params (string Name, object? Value)[] query)
        {
            var request = new RestRequest(resource);
            foreach (var (name, value) in query)
                if (value is not null && value.ToString() != string.Empty)
                    request.AddQueryParameter(name, value.ToString());

            var response = await _restClient.ExecuteAsync(request);
            EnsureSuccess(response);
            return JsonSerializer.Deserialize<T>(response.Content!, JsonOptions)!;
        }

        protected async Task<RestResponse> SendAsync(Method method, string resource, object? body = null)
        {
            var request = new RestRequest(resource, method);
            if (body is not null) request.AddJsonBody(body);
            var response = await _restClient.ExecuteAsync(request);
            EnsureSuccess(response);
            return response;
        }

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        /// <summary>Convierte los errores del Api (ProblemDetails) en BackendException.</summary>
        private static void EnsureSuccess(RestResponse response)
        {
            if (response.IsSuccessful) return;

            var status = (int)response.StatusCode;
            if (status == 0)
                throw new BackendException(503, "No se ha podido conectar con el servidor. Inténtalo de nuevo en unos minutos.");

            string message = status switch
            {
                401 => "Tu sesión ha caducado. Vuelve a iniciar sesión.",
                403 => "No tienes permiso para realizar esta acción.",
                404 => "El recurso solicitado no existe.",
                _ => "No se ha podido completar la operación."
            };
            Dictionary<string, string[]>? errors = null;
            try
            {
                using var doc = JsonDocument.Parse(response.Content ?? "{}");
                if (doc.RootElement.TryGetProperty("detail", out var detail) && detail.ValueKind == JsonValueKind.String)
                    message = detail.GetString()!;
                if (doc.RootElement.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Object)
                    errors = errs.Deserialize<Dictionary<string, string[]>>();
            }
            catch (JsonException) { }

            throw new BackendException(status, message, errors);
        }
    }
}
