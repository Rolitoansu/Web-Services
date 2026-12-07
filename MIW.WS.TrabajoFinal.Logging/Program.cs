using MIW.WS.TrabajoFinal.Logging.Data;
using MIW.WS.TrabajoFinal.Logging.Services;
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
            Description = "Estaciones de servicio de Asturias - Logging Web Service"
        };
        return Task.CompletedTask;
    });
});

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddDbContext<DataContext>(options => { if (connectionString.StartsWith("Server")) options.UseSqlServer(connectionString); else options.UseSqlite(connectionString); });

builder.Services.AddSingleton<ApiKeyService>();
builder.Services.AddSingleton<SecurityService>();

// Consultar logs exige token de Admin, validado contra el servicio Auth (SOAP) como en el Api.
// Enviar logs (POST) exige la API key del servicio emisor (cabecera X-Api-Key).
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
             var claims = await securityService.ValidateTokenAsync(token);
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
app.Run();
