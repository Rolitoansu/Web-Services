using Grpc.Core;
using Grpc.Net.Client;
using MIW.WS.TrabajoFinal.Collector.Grpc;
using MIW.WS.TrabajoFinal.Collector.Services;

namespace MIW.WS.TrabajoFinal.Collector
{
    /// <summary>
    /// Cada ApplicationSettings:IntervalMinutes descarga los precios del Ministerio y los
    /// envía al Api por gRPC (ApplicationSettings:ApiGrpcEndPoint).
    /// </summary>
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IConfiguration _configuration;
        private readonly MitmaService _mitmaService;

        public Worker(ILogger<Worker> logger, IConfiguration configuration, MitmaService mitmaService)
        {
            _logger = logger;
            _configuration = configuration;
            _mitmaService = mitmaService;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var interval = TimeSpan.FromMinutes(_configuration.GetValue("ApplicationSettings:IntervalMinutes", 30));
            var retry = TimeSpan.FromMinutes(1);

            using var channel = GrpcChannel.ForAddress(_configuration.GetValue<string>("ApplicationSettings:ApiGrpcEndPoint")!,
                new GrpcChannelOptions
                {
                    // Certificados autofirmados entre contenedores.
                    HttpHandler = new SocketsHttpHandler
                    {
                        SslOptions = { RemoteCertificateValidationCallback = (sender, certificate, chain, errors) => true }
                    }
                });
            var client = new Ingesta.IngestaClient(channel);
            var headers = new Metadata { { "x-api-key", _configuration.GetValue<string>("ApplicationSettings:CollectorApiKey") ?? "" } };

            while (!stoppingToken.IsCancellationRequested)
            {
                var wait = interval;
                try
                {
                    var request = await _mitmaService.GetEstacionesAsync(stoppingToken);
                    var reply = await client.UpsertEstacionesAsync(request, headers, cancellationToken: stoppingToken);

                    var message = $"Fecha {request.Fecha}: {reply.EstacionesRecibidas} estaciones enviadas ({reply.EstacionesCreadas} nuevas), {reply.PreciosGuardados} precios.";
                    _logger.LogInformation("{Message}", message);
                    await LoggingService.LogInfo("UpsertEstaciones", message);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // La API del Ministerio devuelve 503 a menudo, o el Api puede no estar listo: reintento pronto.
                    _logger.LogError(ex, "Error en la recolección");
                    await LoggingService.LogError("UpsertEstaciones", $"Error en la recolección: {ex.Message}");
                    wait = retry;
                }

                await Task.Delay(wait, stoppingToken).ContinueWith(_ => { });
            }
        }
    }
}
