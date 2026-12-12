using System.Threading.Channels;
using Newtonsoft.Json;
using RestSharp;

namespace MIW.WS.TrabajoFinal.Api.Services
{
    public class LoggingService : BackgroundService
    {
        private record Entry(string Service, string Resource, string Method, string Message, string Level);

        private const string ServiceName = "MIW.WS.TrabajoFinal.Api";
        private const int Capacity = 1000;
        private const int Attempts = 3;

        private static readonly Channel<Entry> Queue = Channel.CreateBounded<Entry>(
            new BoundedChannelOptions(Capacity) { FullMode = BoundedChannelFullMode.DropOldest });

        private static IConfiguration _configuration = null!;

        public static void Initialize(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public static Task LogInfo(HttpRequest request, string message = "Information message") =>
            Enqueue(request, message, LogLevel.Information);

        public static Task LogWarning(HttpRequest request, string message = "Warning message") =>
            Enqueue(request, message, LogLevel.Warning);

        public static Task LogError(HttpRequest request, string message = "Error message") =>
            Enqueue(request, message, LogLevel.Error);

        public static Task LogInfo(string task, string message) => Enqueue(ServiceName, task, "TASK", message, LogLevel.Information);

        public static Task LogWarning(string task, string message) => Enqueue(ServiceName, task, "TASK", message, LogLevel.Warning);

        private static Task Enqueue(HttpRequest request, string message, LogLevel level)
        {
            var id = CorrelationId.Get(request.HttpContext);
            return Enqueue($"{request.Scheme}://{request.Host}{request.PathBase.Value}",
                request.Path.Value + request.QueryString.Value, request.Method,
                id is null ? message : $"{message} [cid={id}]", level);
        }

        private static Task Enqueue(string service, string resource, string method, string message, LogLevel level)
        {
            if (_configuration.GetValue<bool>("ApplicationSettings:EnableLogging"))
                Queue.Writer.TryWrite(new Entry(Cut(service, 200), Cut(resource, 2000), method, Cut(message, 2000), level.ToString()));
            return Task.CompletedTask;
        }

        private static string Cut(string value, int max) => value.Length <= max ? value : value[..max];

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_configuration.GetValue<bool>("ApplicationSettings:EnableLogging")) return;

            using var client = new RestClient(new RestClientOptions(_configuration["ApplicationSettings:LoggingEndPoint"]!)
            {
                RemoteCertificateValidationCallback = (_, certificate, _, errors) => ServiceCertificate.IsTrusted(certificate, errors),
                Timeout = TimeSpan.FromSeconds(3)
            });

            try
            {
                await foreach (var entry in Queue.Reader.ReadAllAsync(stoppingToken))
                    await SendAsync(client, entry, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
        }

        private static async Task SendAsync(RestClient client, Entry entry, CancellationToken stoppingToken)
        {
            for (var attempt = 1; ; attempt++)
            {
                var request = new RestRequest("", Method.Post);
                request.AddHeader("X-Api-Key", _configuration["ApplicationSettings:LoggingApiKey"] ?? string.Empty);
                request.AddStringBody(JsonConvert.SerializeObject(entry), ContentType.Json);
                var response = await client.ExecuteAsync(request, stoppingToken);
                if (response.IsSuccessful) return;

                var permanent = (int)response.StatusCode is >= 400 and < 500;
                if (permanent || attempt == Attempts)
                {
                    Console.Error.WriteLine($"No se pudo enviar el log ({(int)response.StatusCode}): {entry.Level} {entry.Message}");
                    return;
                }
                await Task.Delay(TimeSpan.FromSeconds(attempt), stoppingToken);
            }
        }
    }
}
