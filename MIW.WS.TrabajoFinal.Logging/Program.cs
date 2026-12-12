using MIW.WS.TrabajoFinal.Logging.Data;
using MIW.WS.TrabajoFinal.Logging.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
ServiceCertificate.Initialize(builder.Configuration);
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info = new OpenApiInfo
        {
            Version = "v1",
            Title = "MIW WS Trabajo Final",
            Description = "Estaciones de servicio de Asturias - Logging Web Service"
        };
        return Task.CompletedTask;
    });
    options.AddSecurity();
});

RequireSettings(builder.Configuration, "ConnectionStrings:DefaultConnection", "ApplicationSettings:SecurityEndPoint", "ApplicationSettings:ApiKeys:api", "ApplicationSettings:ApiKeys:auth");

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddDbContext<DataContext>(options => { if (connectionString.StartsWith("Server")) options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()); else options.UseSqlite(connectionString); });

builder.Services.AddSingleton<ApiKeyService>();
builder.Services.AddSingleton<SecurityService>();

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
             catch (Exception ex) when (ex is System.ServiceModel.CommunicationException or TimeoutException)
             {
                 context.HttpContext.Items["AuthUnavailable"] = true;
                 context.Fail(ex.Message);
                 return;
             }
             if (claims != null)
             {
                 var claimsIdentity = new ClaimsIdentity(claims, JwtBearerDefaults.AuthenticationScheme, ClaimTypes.Name, ClaimTypes.Role);
                 context.Principal = new ClaimsPrincipal(claimsIdentity);
                 context.Success();
             }
             else
             {
                 context.Fail("Invalid token!!");
             }
         },
         OnChallenge = async context =>
         {
             if (!context.HttpContext.Items.ContainsKey("AuthUnavailable")) return;
             context.HandleResponse();
             await Results.Problem(detail: "El servicio de autenticación no está disponible.",
                 statusCode: StatusCodes.Status503ServiceUnavailable).ExecuteAsync(context.HttpContext);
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

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("ApplicationSettings:EnableSwagger"))
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Logging Web Service v1");
    });
}

using (var serviceScope = app.Services.GetRequiredService<IServiceScopeFactory>().CreateScope())
{
    var context = serviceScope.ServiceProvider.GetRequiredService<DataContext>();
    context.Database.EnsureCreated();
}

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
