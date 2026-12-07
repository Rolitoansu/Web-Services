using MIW.WS.TrabajoFinal.Api.Data;
using MIW.WS.TrabajoFinal.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace MIW.WS.TrabajoFinal.Api.Services
{
    /// <summary>
    /// Carga inicial: si la BD no tiene municipios ni estaciones, la rellena con los datos
    /// del Ministerio. A partir de ahí los datos solo cambian mediante la API (admin).
    /// <para>
    /// Se ejecuta en segundo plano para que la API arranque aunque el Ministerio no responda
    /// (devuelve 503 a menudo): reintenta cada ApplicationSettings:SeedRetryMinutes.
    /// Si ApplicationSettings:SeedFile apunta a un JSON con el formato del Ministerio,
    /// se usa ese fichero en lugar de la API.
    /// </para>
    /// </summary>
    public class DatabaseSeeder : BackgroundService
    {
        private const string Task = "SeedDatabase";
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly MitmaService _mitmaService;
        private readonly ILogger<DatabaseSeeder> _logger;

        public DatabaseSeeder(IServiceScopeFactory scopeFactory, IConfiguration configuration, MitmaService mitmaService,
            ILogger<DatabaseSeeder> logger)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
            _mitmaService = mitmaService;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<DataContext>();
                if (await context.Municipios.AnyAsync(stoppingToken) || await context.Estaciones.AnyAsync(stoppingToken))
                    return; // ya se cargó en un arranque anterior
            }

            var retry = TimeSpan.FromMinutes(_configuration.GetValue("ApplicationSettings:SeedRetryMinutes", 1));
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var datos = await ObtenerDatosAsync(stoppingToken);
                    await GuardarAsync(datos, stoppingToken);
                    return;
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning("Carga inicial fallida, se reintentará en {Retry}: {Error}", retry, ex.Message);
                    await LoggingService.LogWarning(Task, $"Carga inicial fallida, se reintentará: {ex.Message}");
                    await System.Threading.Tasks.Task.Delay(retry, stoppingToken).ContinueWith(_ => { });
                }
            }
        }

        private async Task<MitmaDatos> ObtenerDatosAsync(CancellationToken cancellationToken)
        {
            var seedFile = _configuration.GetValue<string>("ApplicationSettings:SeedFile");
            if (!string.IsNullOrWhiteSpace(seedFile) && File.Exists(seedFile))
            {
                _logger.LogInformation("Carga inicial desde el fichero {File}", seedFile);
                return MitmaService.Parse(await File.ReadAllTextAsync(seedFile, cancellationToken));
            }
            return await _mitmaService.DescargarAsync(cancellationToken);
        }

        private async Task GuardarAsync(MitmaDatos datos, CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<DataContext>();

            var combustibles = await context.Combustibles.ToDictionaryAsync(c => c.Codigo, cancellationToken);
            var municipios = new Dictionary<int, Municipio>();
            int precios = 0;

            foreach (var e in datos.Estaciones.DistinctBy(e => e.ExtCode))
            {
                if (!municipios.TryGetValue(e.MunicipioId, out var municipio))
                {
                    municipio = new Municipio { MunicipioId = e.MunicipioId, Nombre = e.MunicipioNombre };
                    municipios[e.MunicipioId] = municipio;
                    context.Municipios.Add(municipio);
                }

                var estacion = new EstacionDeServicio
                {
                    ExtCode = e.ExtCode, Rotulo = e.Rotulo, Horario = e.Horario, Direccion = e.Direccion,
                    Localidad = e.Localidad, CodigoPostal = e.CodigoPostal, Latitud = e.Latitud, Longitud = e.Longitud,
                    Margen = e.Margen, Remision = e.Remision, TipoVenta = e.TipoVenta, Municipio = municipio,
                    UltimaActualizacion = DateTime.Now
                };
                foreach (var p in e.Precios)
                {
                    if (!combustibles.TryGetValue(p.CombustibleCodigo, out var combustible)) continue;
                    estacion.Precios.Add(new PrecioCombustible { Combustible = combustible, Fecha = datos.Fecha, Precio = Math.Round(p.Precio, 3) });
                    precios++;
                }
                context.Estaciones.Add(estacion);
            }

            await context.SaveChangesAsync(cancellationToken);

            var mensaje = $"Carga inicial completada ({datos.Fecha:yyyy-MM-dd}): {municipios.Count} municipios, {datos.Estaciones.Count} estaciones, {precios} precios.";
            _logger.LogInformation("{Mensaje}", mensaje);
            await LoggingService.LogInfo(Task, mensaje);
        }
    }
}
