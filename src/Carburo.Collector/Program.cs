using Carburo.Collector;
using Carburo.Collector.Mitma;
using Carburo.Contracts.Ingesta.V1;
using Carburo.Shared.Hosting;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.AddCarburoDefaults("collector");

builder.Services.Configure<CollectorOptions>(builder.Configuration.GetSection(CollectorOptions.SectionName));
var opciones = builder.Configuration.GetSection(CollectorOptions.SectionName).Get<CollectorOptions>() ?? new CollectorOptions();

builder.Services.AddSingleton(TimeProvider.System);

// API del Ministerio: lenta e intermitente (503 frecuentes) → reintentos con backoff y timeouts amplios.
builder.Services.AddHttpClient<MitmaClient>(c =>
    {
        c.BaseAddress = new Uri(opciones.MitmaBaseUrl);
        c.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        c.DefaultRequestHeaders.UserAgent.ParseAdd("Carburo-Collector/1.0");
    })
    .AddStandardResilienceHandler(r =>
    {
        r.AttemptTimeout.Timeout = TimeSpan.FromSeconds(60);
        r.CircuitBreaker.SamplingDuration = TimeSpan.FromMinutes(2);
        r.Retry.MaxRetryAttempts = 4;
        r.Retry.Delay = TimeSpan.FromSeconds(5);
        r.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(5);
    });

// Cliente gRPC hacia Data, autenticado con API key en los metadatos de cada llamada.
builder.Services.AddGrpcClient<IngestaEstaciones.IngestaEstacionesClient>(o => o.Address = new Uri(opciones.DataGrpcUrl))
    .AddCallCredentials((_, metadata, sp) =>
    {
        metadata.Add("x-api-key", sp.GetRequiredService<IOptions<CollectorOptions>>().Value.DataApiKey);
        return Task.CompletedTask;
    })
    // Red interna de Docker sin TLS: se permite enviar credenciales por un canal no cifrado.
    .ConfigureChannel(o => o.UnsafeUseInsecureChannelCallCredentials = true);

builder.Services.AddScoped<RecoleccionService>();
builder.Services.AddHostedService<CollectorWorker>();

await builder.Build().RunAsync();
