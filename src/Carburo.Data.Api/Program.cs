using System.Text.Json.Serialization;
using Carburo.Data.Api.Grpc;
using Carburo.Data.Api.Infrastructure;
using Carburo.Data.Api.Services;
using Carburo.Shared.Hosting;
using Carburo.Shared.OpenApi;
using Carburo.Shared.Persistence;
using Carburo.Shared.Security;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddCarburoDefaults("data-service");

builder.Services.AddDbContext<DataDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DataDb"), sql =>
    {
        sql.UseNetTopologySuite();
        sql.EnableRetryOnFailure();
    }));

builder.Services.AddCarburoAuthentication(builder.Configuration);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddGrpc();
builder.Services.AddOpenApi(o => o.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<EstacionesService>();
builder.Services.AddScoped<CatalogoService>();
builder.Services.AddScoped<FavoritasService>();
builder.Services.AddScoped<IngestaService>();

var app = builder.Build();

app.UseCarburoDefaults();

if (app.Configuration.GetValue("OpenApi:Enabled", true))
{
    app.MapOpenApi();
    app.MapScalarApiReference(o => o.WithTitle("Carburo · Data API"));
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// gRPC solo en el puerto interno HTTP/2 (Kestrel:Endpoints:Grpc). REST nunca lo expone.
var grpcPort = app.Configuration.GetValue("Grpc:Port", 8081);
app.MapGrpcService<IngestaEstacionesGrpcService>().RequireHost($"*:{grpcPort}");

await app.MigrateDatabaseAsync<DataDbContext>();
await app.RunAsync();
