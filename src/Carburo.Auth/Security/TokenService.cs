using System.Security.Claims;
using System.Security.Cryptography;
using Carburo.Auth.Domain;
using Carburo.Shared.Security;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Options;

namespace Carburo.Auth.Security;

public sealed record TokenEmitido(string AccessToken, DateTimeOffset ExpiraEn);

public sealed class TokenService(SigningKeyProvider claves, IOptions<AuthTokenOptions> options, TimeProvider tiempo)
{
    private readonly JsonWebTokenHandler _handler = new() { MapInboundClaims = false };
    private AuthTokenOptions Opciones => options.Value;

    public TokenEmitido CrearAccessToken(Usuario usuario, string rol)
    {
        var ahora = tiempo.GetUtcNow();
        var expira = ahora.AddMinutes(Opciones.AccessTokenMinutes);

        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Opciones.Issuer,
            Audience = Opciones.Audience,
            IssuedAt = ahora.UtcDateTime,
            NotBefore = ahora.UtcDateTime,
            Expires = expira.UtcDateTime,
            SigningCredentials = claves.SigningCredentials,
            Subject = new ClaimsIdentity(
            [
                new Claim(CarburoClaims.Subject, usuario.Id.ToString()),
                new Claim(CarburoClaims.Email, usuario.Email),
                new Claim(CarburoClaims.Name, usuario.Nombre),
                new Claim(CarburoClaims.Role, rol),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
            ])
        });

        return new TokenEmitido(token, expira);
    }

    /// <summary>Valida un access token emitido por este servicio. Devuelve null si no es válido.</summary>
    public async Task<ClaimsIdentity?> ValidarAsync(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;

        var resultado = await _handler.ValidateTokenAsync(token, new TokenValidationParameters
        {
            ValidIssuer = Opciones.Issuer,
            ValidAudience = Opciones.Audience,
            IssuerSigningKey = claves.PublicKey,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            NameClaimType = CarburoClaims.Name,
            RoleClaimType = CarburoClaims.Role,
            ClockSkew = TimeSpan.FromSeconds(30)
        });

        return resultado.IsValid ? resultado.ClaimsIdentity : null;
    }

    /// <summary>Refresh token opaco de 256 bits aleatorios (base64url).</summary>
    public static string NuevoRefreshToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string refreshToken) =>
        Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(refreshToken)));
}
