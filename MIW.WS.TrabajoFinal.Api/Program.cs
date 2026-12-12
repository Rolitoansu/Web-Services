using MIW.WS.TrabajoFinal.Api.Data;
using MIW.WS.TrabajoFinal.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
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
    options.AddBearerSecurity();
});

RequireSettings(builder.Configuration, "ConnectionStrings:DefaultConnection", "ApplicationSettings:SecurityEndPoint", "ApplicationSettings:LoggingEndPoint", "ApplicationSettings:LoggingApiKey");

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddDbContext<DataContext>(options => { if (connectionString.StartsWith("Server")) options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()); else options.UseSqlite(connectionString); });

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<SecurityService>();
builder.Services.AddSingleton<LogsService>();
builder.Services.AddSingleton<MitmaService>();
builder.Services.AddHostedService<DatabaseSeeder>();
LoggingService.Initialize(builder.Configuration);
builder.Services.AddHostedService<LoggingService>();
ServiceCertificate.Initialize(builder.Configuration);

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
                 context.NoResult();
                 return;
             }

             var securityService = context.HttpContext.RequestServices.GetRequiredService<SecurityService>();
             List<Claim>? claims;
             try
             {
                 claims = await securityService.ValidateTokenAsync(token);
             }
             catch (AuthServiceException ex)
             {
                 await LoggingService.LogError(context.HttpContext.Request, "Auth no disponible: " + ex.Message);
                 context.HttpContext.Items["AuthUnavailable"] = true;
                 context.Fail(ex.Message);
                 return;
             }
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
         OnChallenge = async context =>
         {
             if (!context.HttpContext.Items.ContainsKey("AuthUnavailable")) return;
             context.HandleResponse();
             await Results.Problem(detail: "El servicio de autenticación no está disponible.",
                 statusCode: StatusCodes.Status503ServiceUnavailable).ExecuteAsync(context.HttpContext);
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
else
{
    app.UseExceptionHandler();
}
app.UseStatusCodePages();
app.UseCorrelationId();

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
app.MapGet("/health", async (DataContext db) => await db.Database.CanConnectAsync()
    ? Results.Ok(new { status = "Healthy" })
    : Results.Json(new { status = "Unhealthy" }, statusCode: StatusCodes.Status503ServiceUnavailable));
app.Run();

static void RequireSettings(IConfiguration configuration, params string[] keys)
{
    var missing = keys.Where(k => string.IsNullOrWhiteSpace(configuration[k])).ToList();
    if (missing.Count > 0)
        throw new InvalidOperationException(
            "Faltan ajustes obligatorios: " + string.Join(", ", missing) +
            ". Defínelos como variables de entorno (p.ej. ApplicationSettings__JwtSecret) o en appsettings.Development.json.");
}
