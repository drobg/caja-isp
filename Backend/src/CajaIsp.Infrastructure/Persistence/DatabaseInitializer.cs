using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CajaIsp.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>Aplica migraciones pendientes (incluye SPs/funciones y datos semilla de catálogos).</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CajaIspDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitializer));

        var pending = (await db.Database.GetPendingMigrationsAsync(ct)).ToList();
        if (pending.Count == 0)
        {
            logger.LogInformation("Base de datos al día, sin migraciones pendientes");
            return;
        }
        logger.LogInformation("Aplicando {Cantidad} migraciones: {Migraciones}", pending.Count, string.Join(", ", pending));
        await db.Database.MigrateAsync(ct);
        logger.LogInformation("Migraciones aplicadas correctamente");
    }
}
