using Carburo.Shared.Correlation;
using Carburo.Shared.Logging;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Carburo.Shared.Hosting;

/// <summary>Configuración transversal común a todos los microservicios.</summary>
public static class ServiceDefaultsExtensions
{
    /// <summary>
    /// Logging centralizado, propagación del id de correlación en las llamadas salientes,
    /// errores como ProblemDetails (RFC 9457) y health checks.
    /// </summary>
    public static IHostApplicationBuilder AddCarburoDefaults(this IHostApplicationBuilder builder, string serviceName)
    {
        builder.AddCarburoRemoteLogging(serviceName);

        builder.Services.AddTransient<CorrelationIdDelegatingHandler>();
        builder.Services.ConfigureHttpClientDefaults(http => http.AddHttpMessageHandler<CorrelationIdDelegatingHandler>());

        builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
        {
            ctx.ProblemDetails.Instance ??= ctx.HttpContext.Request.Path;
            ctx.ProblemDetails.Extensions["correlationId"] = CorrelationId.Current ?? ctx.HttpContext.TraceIdentifier;
            ctx.ProblemDetails.Extensions.Remove("traceId");
        });
        builder.Services.AddHealthChecks();

        return builder;
    }

    /// <summary>Middleware común. Debe llamarse lo primero del pipeline.</summary>
    public static WebApplication UseCarburoDefaults(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.MapHealthChecks("/health");
        return app;
    }
}
