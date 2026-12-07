using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Carburo.Shared.Security;

public sealed class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    /// <summary>Clientes autorizados: nombre del servicio → API key.</summary>
    public Dictionary<string, string> Keys { get; set; } = new();
}

/// <summary>
/// Autenticación servicio-a-servicio mediante la cabecera <c>X-Api-Key</c>.
/// Si la clave es válida el principal recibe el rol <see cref="CarburoRoles.Service"/>.
/// </summary>
public sealed class ApiKeyAuthenticationHandler(
    IOptionsMonitor<ApiKeyAuthenticationOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<ApiKeyAuthenticationOptions>(options, logger, encoder)
{
    public const string SchemeName = "ApiKey";
    public const string HeaderName = "X-Api-Key";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var provided = Request.Headers[HeaderName].FirstOrDefault();
        if (string.IsNullOrEmpty(provided)) return Task.FromResult(AuthenticateResult.NoResult());

        var providedBytes = Encoding.UTF8.GetBytes(provided);
        foreach (var (client, key) in Options.Keys)
        {
            if (string.IsNullOrEmpty(key)) continue;
            // Comparación en tiempo constante para no filtrar información por tiempos.
            if (!CryptographicOperations.FixedTimeEquals(providedBytes, Encoding.UTF8.GetBytes(key))) continue;

            var identity = new ClaimsIdentity(
                [new Claim(CarburoClaims.Name, client), new Claim(CarburoClaims.Role, CarburoRoles.Service)],
                SchemeName, CarburoClaims.Name, CarburoClaims.Role);
            var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }

        return Task.FromResult(AuthenticateResult.Fail("API key no válida."));
    }
}
