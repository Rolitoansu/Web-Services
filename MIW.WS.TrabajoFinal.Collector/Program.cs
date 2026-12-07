using MIW.WS.TrabajoFinal.Collector;
using MIW.WS.TrabajoFinal.Collector.Services;

var builder = Host.CreateApplicationBuilder(args);

LoggingService.Initialize(builder.Configuration);
builder.Services.AddSingleton<MitmaService>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
