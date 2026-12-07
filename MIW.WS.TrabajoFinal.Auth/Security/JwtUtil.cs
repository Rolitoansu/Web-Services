using System.Security.Claims;
using System.Text;
using MIW.WS.TrabajoFinal.Auth.Model;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace MIW.WS.TrabajoFinal.Auth.Security
{
    /// <summary>Generación y validación de JWT firmados con HMAC-SHA256.</summary>
    public static class JwtUtil
    {
        private const string Issuer = "es.uniovi.miw.ws.trabajofinal";
        private const string Audience = "es.uniovi.miw.ws.trabajofinal.api";

        public static readonly TimeSpan ExpirationTime = TimeSpan.FromHours(1);

        private static SymmetricSecurityKey _key = null!;

        private static readonly JsonWebTokenHandler Handler = new() { MapInboundClaims = false };

        /// <summary>La clave se lee de ApplicationSettings:JwtSecret (mínimo 32 caracteres).</summary>
        public static void Initialize(IConfiguration configuration)
        {
            var secret = configuration.GetValue<string>("ApplicationSettings:JwtSecret");
            if (string.IsNullOrEmpty(secret) || secret.Length < 32)
                throw new InvalidOperationException("ApplicationSettings:JwtSecret debe tener al menos 32 caracteres.");
            _key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        }

        public static string GenerateToken(User user)
        {
            DateTime now = DateTime.UtcNow;

            var descriptor = new SecurityTokenDescriptor
            {
                // Información de la identidad del usuario.
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim("sub", user.Id.ToString()),
                    new Claim("name", user.Name),
                    new Claim("email", user.Email),
                    new Claim("role", user.Role.ToString())
                }),

                // Emisor y destinatario.
                Issuer = Issuer,
                Audience = Audience,

                // Condiciones temporales.
                IssuedAt = now,
                NotBefore = now,
                Expires = now.Add(ExpirationTime),

                // Protección mediante HMAC-SHA256.
                SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.HmacSha256)
            };

            return Handler.CreateToken(descriptor);
        }

        public static Task<TokenValidationResult> ValidateTokenAsync(string token)
        {
            var parameters = new TokenValidationParameters
            {
                // Protección criptográfica y algoritmo admitido.
                RequireSignedTokens = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = _key,
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },

                // Emisor y destinatario esperados.
                ValidateIssuer = true,
                ValidIssuer = Issuer,
                ValidateAudience = true,
                ValidAudience = Audience,

                // Caducidad y validez temporal.
                RequireExpirationTime = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,

                NameClaimType = "name",
                RoleClaimType = "role"
            };

            return Handler.ValidateTokenAsync(token, parameters);
        }
    }
}
