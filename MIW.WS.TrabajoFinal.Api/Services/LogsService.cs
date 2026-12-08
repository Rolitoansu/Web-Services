using System.Text.Json;
using MIW.WS.TrabajoFinal.Api.DTOs;
using RestSharp;

namespace MIW.WS.TrabajoFinal.Api.Services
{
    public class LogsService
    {
        private record LogPage(List<LogDTO> Items, int Page, int PageSize, int TotalItems, int TotalPages);

        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
        private readonly IConfiguration _configuration;

        public LogsService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // Devuelve null si el servicio de Logging no responde correctamente
        public async Task<PagedResultDTO<LogDTO>?> GetLogsAsync(string token, string? service, string? level,
            DateTime? from, DateTime? to, int page, int limit)
        {
            var options = new RestClientOptions(_configuration.GetValue<string>("ApplicationSettings:LoggingEndPoint")!)
            {
                RemoteCertificateValidationCallback = (sender, certificate, chain, errors) => true,
                Timeout = TimeSpan.FromSeconds(10)
            };
            var request = new RestRequest();
            request.AddHeader("Authorization", "Bearer " + token);
            request.AddQueryParameter("page", page.ToString());
            request.AddQueryParameter("pageSize", limit.ToString());
            if (!string.IsNullOrWhiteSpace(service)) request.AddQueryParameter("service", service);
            if (!string.IsNullOrWhiteSpace(level)) request.AddQueryParameter("level", level);
            if (from.HasValue) request.AddQueryParameter("from", from.Value.ToString("s"));
            if (to.HasValue) request.AddQueryParameter("to", to.Value.ToString("s"));

            var response = await new RestClient(options).ExecuteAsync(request);
            if (!response.IsSuccessful || response.Content is null) return null;

            var result = JsonSerializer.Deserialize<LogPage>(response.Content, JsonOptions)!;
            return new PagedResultDTO<LogDTO>(result.Items, result.Page, result.PageSize, result.TotalItems, result.TotalPages);
        }
    }
}
