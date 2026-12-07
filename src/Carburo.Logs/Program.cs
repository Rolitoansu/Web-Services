using System.Text.Json.Serialization;
using Carburo.Logs.Infrastructure;
using Carburo.Logs.Services;
using Carburo.Shared.Hosting;
using Carburo.Shared.Logging;
using Carburo.Shared.OpenApi;
using Carburo.Shared.Persistence;
using Carburo.Shared.Security;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Los logs propios se guardan directamente en la BD (se registra antes que el sink HTTP por defecto).
builder.Services.AddSingleton<ILogBatchSink, DbLogBatchSink>();
builder.AddCarburoDefaults("logs-service");
// Evita bucles: los comandos SQL que guardan logs no deben generar más logs.
builder.Logging.AddFilter<RemoteLoggerProvider>("Microsoft.EntityFrameworkCore", LogLevel.None);

builder.Services.AddDbContext<LogsDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("LogsDb"), sql => sql.EnableRetryOnFailure()));

builder.Services.AddCarburoAuthentication(builder.Configuration);
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi(o => o.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<LogsService>();
builder.Services.AddHostedService<RetencionLogsService>();

var app = builder.Build();

app.UseCarburoDefaults();

if (app.Configuration.GetValue("OpenApi:Enabled", true))
{
    app.MapOpenApi();
    app.MapScalarApiReference(o => o.WithTitle("Carburo · Logs API"));
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await app.MigrateDatabaseAsync<LogsDbContext>();
await app.RunAsync();
