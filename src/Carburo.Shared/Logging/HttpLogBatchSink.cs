using System.Net.Http.Json;
using Carburo.Shared.Contracts;
using Microsoft.Extensions.Options;

namespace Carburo.Shared.Logging;

/// <summary>Envía los lotes a <c>POST {Url}/api/v1/logs</c> autenticándose con API key.</summary>
public sealed class HttpLogBatchSink(IHttpClientFactory httpClientFactory, IOptions<RemoteLoggingOptions> options)
    : ILogBatchSink
{
    public const string HttpClientName = "carburo-logs";

    public async Task WriteAsync(IReadOnlyList<LogEntryDto> batch, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/logs")
        {
            Content = JsonContent.Create(batch)
        };
        request.Headers.Add(Security.ApiKeyAuthenticationHandler.HeaderName, options.Value.ApiKey);

        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
