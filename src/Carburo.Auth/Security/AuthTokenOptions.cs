namespace Carburo.Auth.Security;

/// <summary>Configuración de emisión de tokens (sección "Jwt").</summary>
public sealed class AuthTokenOptions
{
    public string Issuer { get; set; } = "carburo-auth";
    public string Audience { get; set; } = "carburo-api";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;

    /// <summary>Ruta del PEM con la clave privada RSA. Si no existe se genera al arrancar.</summary>
    public string PrivateKeyPath { get; set; } = "keys/jwt-signing-key.pem";
}
