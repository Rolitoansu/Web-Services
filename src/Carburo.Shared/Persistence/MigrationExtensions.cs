using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Carburo.Shared.Persistence;

public static class MigrationExtensions
{
    /// <summary>
    /// Aplica las migraciones de EF Core pendientes al arrancar (configurable con
    /// <c>Database:MigrateOnStartup</c>). Reintenta porque, en Docker, SQL Server puede
    /// tardar en aceptar conexiones aunque el contenedor ya esté levantado.
    /// </summary>
    public static async Task MigrateDatabaseAsync<TContext>(this IHost host, int maxAttempts = 10)
        where TContext : DbContext
    {
        var configuration = host.Services.GetRequiredService<IConfiguration>();
        if (!configuration.GetValue("Database:MigrateOnStartup", true)) return;

        var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Carburo.Migrations");
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var scope = host.Services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<TContext>();
                await db.Database.MigrateAsync();
                logger.LogInformation("Migraciones de {Context} aplicadas", typeof(TContext).Name);
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                logger.LogWarning("BD no disponible para {Context} (intento {Attempt}/{Max}): {Error}",
                    typeof(TContext).Name, attempt, maxAttempts, ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(Math.Min(30, 2 * attempt)));
            }
        }
    }
}
