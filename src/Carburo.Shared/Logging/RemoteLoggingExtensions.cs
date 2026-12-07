using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Carburo.Shared.Logging;

public static class RemoteLoggingExtensions
{
    /// <summary>
    /// Registra el logging centralizado: cola + proveedor "Remote" + envío por lotes en segundo plano.
    /// </summary>
    public static IHostApplicationBuilder AddCarburoRemoteLogging(this IHostApplicationBuilder builder, string serviceName)
    {
        var section = builder.Configuration.GetSection(RemoteLoggingOptions.SectionName);
        builder.Services.Configure<RemoteLoggingOptions>(section);
        builder.Services.PostConfigure<RemoteLoggingOptions>(o => o.ServiceName = serviceName);

        var options = section.Get<RemoteLoggingOptions>() ?? new RemoteLoggingOptions();
        if (!options.Enabled) return builder;

        builder.Services.AddSingleton(new RemoteLogQueue(options.QueueCapacity));
        builder.Services.AddSingleton<ILoggerProvider, RemoteLoggerProvider>();
        builder.Services.AddHostedService<RemoteLogShipper>();

        // Destino por defecto: HTTP hacia Carburo.Logs (un servicio puede registrar otro antes).
        builder.Services.TryAddSingleton<ILogBatchSink, HttpLogBatchSink>();
        builder.Services.AddHttpClient(HttpLogBatchSink.HttpClientName, (sp, client) =>
        {
            var url = sp.GetRequiredService<IOptions<RemoteLoggingOptions>>().Value.Url;
            if (!string.IsNullOrWhiteSpace(url)) client.BaseAddress = new Uri(url.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        // Valores por defecto razonables para no inundar el servicio de logs ni crear bucles
        // (el propio envío por HTTP genera logs de System.Net.Http). La sección
        // Logging:Remote:LogLevel de appsettings permite afinarlos.
        builder.Logging.AddFilter<RemoteLoggerProvider>(null, LogLevel.Information);
        builder.Logging.AddFilter<RemoteLoggerProvider>("Microsoft", LogLevel.Warning);
        builder.Logging.AddFilter<RemoteLoggerProvider>("Microsoft.Hosting.Lifetime", LogLevel.Information);
        builder.Logging.AddFilter<RemoteLoggerProvider>("System", LogLevel.Warning);
        builder.Logging.AddFilter<RemoteLoggerProvider>("System.Net.Http", LogLevel.None);
        builder.Logging.AddFilter<RemoteLoggerProvider>("Polly", LogLevel.None);

        return builder;
    }
}
