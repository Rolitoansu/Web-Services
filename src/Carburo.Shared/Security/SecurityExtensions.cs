using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Carburo.Shared.Security;

public static class SecurityExtensions
{
    /// <summary>
    /// Valida los JWT de Carburo.Auth localmente (firma RS256 con la clave pública publicada
    /// en su JWKS), sin llamar al servicio de autenticación en cada petición. Registra
    /// además el esquema ApiKey y las políticas de autorización comunes.
    /// </summary>
    public static IServiceCollection AddCarburoAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(o =>
            {
                o.Authority = jwt.Authority;
                o.RequireHttpsMetadata = jwt.Authority?.StartsWith("https", StringComparison.OrdinalIgnoreCase) == true;
                o.MapInboundClaims = false;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                    NameClaimType = CarburoClaims.Name,
                    RoleClaimType = CarburoClaims.Role,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            })
            .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.SchemeName,
                o => configuration.GetSection("Security:ApiKeys").Bind(o.Keys));

        services.AddAuthorizationBuilder()
            .AddPolicy(CarburoPolicies.Authenticated, p => p
                .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
                .RequireRole(CarburoRoles.User, CarburoRoles.Admin))
            .AddPolicy(CarburoPolicies.AdminOnly, p => p
                .AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme)
                .RequireRole(CarburoRoles.Admin))
            .AddPolicy(CarburoPolicies.ServiceOnly, p => p
                .AddAuthenticationSchemes(ApiKeyAuthenticationHandler.SchemeName)
                .RequireRole(CarburoRoles.Service));

        return services;
    }
}
