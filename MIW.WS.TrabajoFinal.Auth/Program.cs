using CoreWCF;
using CoreWCF.Channels;
using CoreWCF.Configuration;
using CoreWCF.Description;
using MIW.WS.TrabajoFinal.Auth.Data;
using MIW.WS.TrabajoFinal.Auth.Model;
using MIW.WS.TrabajoFinal.Auth.Security;
using MIW.WS.TrabajoFinal.Auth.Services;
using MIW.WS.TrabajoFinal.Auth.Soap;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

RequireSettings(builder.Configuration, "ConnectionStrings:DefaultConnection", "ApplicationSettings:LoggingEndPoint", "ApplicationSettings:LoggingApiKey", "ApplicationSettings:JwtSecret", "ApplicationSettings:AdminEmail", "ApplicationSettings:AdminPassword");

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddDbContext<DataContext>(options => { if (connectionString.StartsWith("Server")) options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()); else options.UseSqlite(connectionString); });

builder.Services.AddHttpContextAccessor();
LoggingService.Initialize(builder.Configuration);
JwtUtil.Initialize(builder.Configuration);

// SOAP (CoreWCF)
builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.Services.AddSingleton<IServiceBehavior, UseRequestHeadersForMetadataAddressBehavior>();
builder.Services.AddSingleton<AuthService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

using (var serviceScope = app.Services.GetRequiredService<IServiceScopeFactory>().CreateScope())
{
    var context = serviceScope.ServiceProvider.GetRequiredService<DataContext>();
    context.Database.EnsureCreated();

    // Administrador inicial (ApplicationSettings:AdminEmail / AdminPassword)
    var adminEmail = app.Configuration.GetValue<string>("ApplicationSettings:AdminEmail");
    var adminPassword = app.Configuration.GetValue<string>("ApplicationSettings:AdminPassword");
    if (!string.IsNullOrEmpty(adminEmail) && !string.IsNullOrEmpty(adminPassword) && !context.Users.Any(u => u.Role == Role.Admin))
    {
        var admin = new User("Administrador", adminEmail, string.Empty, Role.Admin);
        admin.Password = new PasswordHasher<User>().HashPassword(admin, adminPassword);
        context.Users.Add(admin);
        context.SaveChanges();
    }
}

app.Use(async (context, next) =>
{
    await LoggingService.LogInfo(context.Request, "Request received");
    await next();
});

app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder.AddService<AuthService>(options =>
        options.DebugBehavior.IncludeExceptionDetailInFaults = app.Environment.IsDevelopment());
    serviceBuilder.AddServiceEndpoint<AuthService, IAuthService>(new BasicHttpBinding(BasicHttpSecurityMode.None), "/AuthService.svc");
    // El endpoint HTTPS solo se registra si el servicio escucha por HTTPS (en Docker sí; en local depende del perfil)
    if ((app.Configuration["urls"] ?? string.Empty).Contains("https://"))
        serviceBuilder.AddServiceEndpoint<AuthService, IAuthService>(new BasicHttpBinding(BasicHttpSecurityMode.Transport), "/AuthService.svc");
});

// WSDL en /AuthService.svc?wsdl
var serviceMetadataBehavior = app.Services.GetRequiredService<ServiceMetadataBehavior>();
serviceMetadataBehavior.HttpGetEnabled = true;
serviceMetadataBehavior.HttpsGetEnabled = true;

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
