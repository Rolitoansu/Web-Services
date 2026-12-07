using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Carburo.Shared.Correlation;

/// <summary>
/// Lee (o genera) el id de correlación de cada petición entrante, lo devuelve en la
/// respuesta y lo deja disponible en <see cref="CorrelationId.Current"/> y en el scope de logs.
/// Funciona también para gRPC, cuyos metadatos viajan como cabeceras HTTP/2.
/// </summary>
public sealed class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var incoming = context.Request.Headers[CorrelationId.HeaderName].FirstOrDefault();
        var id = CorrelationId.IsValid(incoming) ? incoming! : CorrelationId.New();

        CorrelationId.Current = id;
        context.TraceIdentifier = id;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationId.HeaderName] = id;
            return Task.CompletedTask;
        });

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id }))
        {
            await next(context);
        }
    }
}
