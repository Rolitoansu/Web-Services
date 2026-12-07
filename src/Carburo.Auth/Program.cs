using Carburo.Auth.Domain;
using Carburo.Auth.Infrastructure;
using Carburo.Auth.Security;
using Carburo.Auth.Services;
using Carburo.Auth.Soap;
using Carburo.Shared.Hosting;
using Carburo.Shared.Persistence;
using CoreWCF;
using CoreWCF.Configuration;
using CoreWCF.Description;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.AddCarburoDefaults("auth-service");

builder.Services.Configure<AuthTokenOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.AddDbContext<AuthDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("AuthDb"), sql => sql.EnableRetryOnFailure()));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<SigningKeyProvider>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddScoped<AuthManager>();
builder.Services.AddHttpContextAccessor();

// ---- SOAP (CoreWCF) ----
builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.Services.AddSingleton<IServiceBehavior, UseRequestHeadersForMetadataAddressBehavior>();
builder.Services.AddSingleton<AuthSoapService>();

var app = builder.Build();

app.UseCarburoDefaults();

app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder.AddService<AuthSoapService>(o =>
        o.DebugBehavior.IncludeExceptionDetailInFaults = app.Environment.IsDevelopment());
    serviceBuilder.AddServiceEndpoint<AuthSoapService, IAuthService>(
        new BasicHttpBinding { MaxReceivedMessageSize = 64 * 1024 }, "/AuthService.svc");
});
// WSDL público en /AuthService.svc?wsdl
app.Services.GetRequiredService<ServiceMetadataBehavior>().HttpGetEnabled = true;

// ---- Publicación de la clave pública (los demás servicios validan JWT sin llamar a Auth) ----
app.MapGet("/.well-known/openid-configuration", (HttpRequest request, IOptions<AuthTokenOptions> options) => Results.Json(new
{
    issuer = options.Value.Issuer,
    jwks_uri = $"{request.Scheme}://{request.Host}/.well-known/jwks.json",
    id_token_signing_alg_values_supported = new[] { "RS256" }
})).ExcludeFromDescription();

app.MapGet("/.well-known/jwks.json", (SigningKeyProvider keys) => Results.Json(new
{
    keys = new[]
    {
        new { kty = keys.PublicJwk.Kty, use = keys.PublicJwk.Use, kid = keys.PublicJwk.Kid, alg = keys.PublicJwk.Alg,
              n = keys.PublicJwk.N, e = keys.PublicJwk.E }
    }
})).ExcludeFromDescription();

app.MapGet("/", () => Results.Redirect("/AuthService.svc?wsdl")).ExcludeFromDescription();

await app.MigrateDatabaseAsync<AuthDbContext>();
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<AuthManager>()
        .SembrarAdminAsync(app.Configuration["Admin:Email"], app.Configuration["Admin:Password"], CancellationToken.None);
}

// Fuerza la creación (o carga) de la clave de firma al arrancar.
_ = app.Services.GetRequiredService<SigningKeyProvider>();

await app.RunAsync();
