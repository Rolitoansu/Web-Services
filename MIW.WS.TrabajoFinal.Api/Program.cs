using MIW.WS.TrabajoFinal.Api.Data;
using MIW.WS.TrabajoFinal.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info = new OpenApiInfo
        {
            Version = "v1",
            Title = "MIW WS Trabajo Final",
            Description = "Estaciones de servicio de Asturias - API Web Services"
        };
        return Task.CompletedTask;
    });
});

RequireSettings(builder.Configuration, "ConnectionStrings:DefaultConnection", "ApplicationSettings:SecurityEndPoint", "ApplicationSettings:LoggingEndPoint", "ApplicationSettings:LoggingApiKey");

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddDbContext<DataContext>(options => { if (connectionString.StartsWith("Server")) options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()); else options.UseSqlite(connectionString); });

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<SecurityService>();
// Carga inicial de la BD con los datos del Ministerio (solo si está vacía)
builder.Services.AddSingleton<MitmaService>();
builder.Services.AddHostedService<DatabaseSeeder>();
LoggingService.Initialize(builder.Configuration);

// Roles: sin token = no autenticado; token válido con rol "User" o "Admin".
// El token se valida preguntando al servicio Auth (SOAP) en cada petición.
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).
 AddJwtBearer(options =>
 {
     options.Events = new JwtBearerEvents
     {
         OnMessageReceived = async context =>
         {
             var token = context.Request.Headers.Authorization.FirstOrDefault()?.Split(" ").Last();
             if (string.IsNullOrEmpty(token))
             {
                 // Petición anónima: solo podrá acceder a los endpoints [AllowAnonymous].
                 context.NoResult();
                 return;
             }

             var securityService = context.HttpContext.RequestServices.GetRequiredService<SecurityService>();
             var claims = await securityService.ValidateTokenAsync(token);
             if (claims != null)
             {
                 var claimsIdentity = new ClaimsIdentity(claims, JwtBearerDefaults.AuthenticationScheme, ClaimTypes.Name, ClaimTypes.Role);
                 context.Principal = new ClaimsPrincipal(claimsIdentity);
                 context.HttpContext.User = context.Principal;
                 await LoggingService.LogInfo(context.HttpContext.Request, "Token validated successfully for user " + context.Principal.Identity!.Name);
                 context.Success();
             }
             else
             {
                 await LoggingService.LogWarning(context.HttpContext.Request, "Invalid token");
                 context.Fail("Invalid token!!");
             }
         },
         OnAuthenticationFailed = context =>
         {
             Console.WriteLine($"Authentication error: {context.Exception.Message}");
             return Task.CompletedTask;
         }
     };

     options.TokenValidationParameters = new TokenValidationParameters
     {
         ValidateIssuer = false,
         ValidateAudience = false,
         ValidateLifetime = false,
         ValidateIssuerSigningKey = false
     };
 });
builder.Services.AddAuthorization();

var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

// Swagger: siempre en Development; en Docker se activa con ApplicationSettings__EnableSwagger=true
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("ApplicationSettings:EnableSwagger"))
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "API Web Services v1");
    });
}

using (var serviceScope = app.Services.GetRequiredService<IServiceScopeFactory>().CreateScope())
{
    var context = serviceScope.ServiceProvider.GetRequiredService<DataContext>();
    context.Database.EnsureCreated();
}

app.Use(async (context, next) =>
{
    await LoggingService.LogInfo(context.Request, "Request received");
    await next();
});

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

// Comprueba al arrancar que están todos los ajustes obligatorios (secretos y URLs).
// En local salen de appsettings.Development.json; en Docker, de variables de entorno (.env).
static void RequireSettings(IConfiguration configuration, params string[] keys)
{
    var missing = keys.Where(k => string.IsNullOrWhiteSpace(configuration[k])).ToList();
    if (missing.Count > 0)
        throw new InvalidOperationException(
            "Faltan ajustes obligatorios: " + string.Join(", ", missing) +
            ". Defínelos como variables de entorno (p.ej. ApplicationSettings__JwtSecret) o en appsettings.Development.json.");
}
