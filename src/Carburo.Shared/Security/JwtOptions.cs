namespace Carburo.Shared.Security;

/// <summary>Parámetros comunes de los JWT emitidos por Carburo.Auth (sección "Jwt").</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Valor del claim "iss" de los tokens.</summary>
    public string Issuer { get; set; } = "carburo-auth";

    /// <summary>Valor del claim "aud" de los tokens.</summary>
    public string Audience { get; set; } = "carburo-api";

    /// <summary>
    /// URL interna de Carburo.Auth desde la que los servicios descargan la clave pública
    /// (<c>/.well-known/openid-configuration</c> → JWKS). Solo la usan los consumidores.
    /// </summary>
    public string? Authority { get; set; }
}
