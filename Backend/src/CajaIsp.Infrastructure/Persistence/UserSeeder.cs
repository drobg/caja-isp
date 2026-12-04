using CajaIsp.Application.Common.Security;
using CajaIsp.Domain;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CajaIsp.Infrastructure.Persistence;

/// <summary>Configuración del seed de usuarios (sección "Seed" o variables <c>Seed__*</c>).</summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";
    public bool Enabled { get; set; } = true;
    /// <summary>Contraseña inicial de los usuarios semilla (debe cumplir la regla de contraseñas).</summary>
    public string DefaultPassword { get; set; } = string.Empty;
}

/// <summary>
/// Crea los usuarios iniciales en el arranque. No va en la migración (HasData) porque correo e
/// identificación se cifran con claves de configuración y la contraseña se hashea con BCrypt.
/// Idempotente: solo crea los usuarios que no existen.
/// </summary>
public static class UserSeeder
{
    private sealed record SeedUser(string Username, string Names, string Lastnames, string Email, string Identification, int RoleId, int? CashId);

    private static readonly SeedUser[] Users =
    [
        new("admin001", "Administrador", "General", "admin001@cajaisp.local", "0900000001", Roles.AdminId, null),
        new("gestor01", "Gabriela", "Gestora", "gestor01@cajaisp.local", "0900000002", Roles.GestorId, null),
        new("cajero01", "Carlos", "Cajero", "cajero01@cajaisp.local", "0900000003", Roles.CajeroId, 1),
        new("cajero02", "Camila", "Cajera", "cajero02@cajaisp.local", "0900000004", Roles.CajeroId, 2),
    ];

    public static async Task SeedUsersAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var options = sp.GetRequiredService<IOptions<SeedOptions>>().Value;
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(UserSeeder));
        if (!options.Enabled)
        {
            logger.LogInformation("Seed de usuarios deshabilitado (Seed:Enabled = false)");
            return;
        }
        if (!DomainRules.IsValidPassword(options.DefaultPassword))
            throw new InvalidOperationException("Seed:DefaultPassword no está configurada o no cumple la regla de contraseñas.");

        var db = sp.GetRequiredService<CajaIspDbContext>();
        var hasher = sp.GetRequiredService<IPasswordHasher>();
        var dataHasher = sp.GetRequiredService<ISensitiveDataHasher>();
        var time = sp.GetRequiredService<TimeProvider>();
        var now = time.GetUtcNow().UtcDateTime;

        var normalized = Users.Select(u => DomainRules.NormalizeUsername(u.Username)).ToList();
        var existing = await db.Users.IgnoreQueryFilters()
            .Where(u => normalized.Contains(u.UsernameNormalized))
            .Select(u => u.UsernameNormalized)
            .ToListAsync(ct);

        var toCreate = Users.Where(u => !existing.Contains(DomainRules.NormalizeUsername(u.Username))).ToList();
        if (toCreate.Count == 0)
        {
            logger.LogInformation("Usuarios semilla ya existen, no se crea ninguno");
            return;
        }

        var passwordHash = hasher.Hash(options.DefaultPassword);
        var created = new List<(SeedUser Seed, User Entity)>();
        foreach (var seed in toCreate)
        {
            var user = User.CreateSeed(seed.Username, seed.Names, seed.Lastnames,
                seed.Email, dataHasher.HashEmail(seed.Email),
                seed.Identification, dataHasher.HashIdentification(seed.Identification),
                passwordHash, seed.RoleId, now);
            db.Users.Add(user);
            created.Add((seed, user));
        }
        await db.SaveChangesAsync(ct);

        // Asignación inicial de cajeros a cajas (usercash), respetando el máximo de 2 por caja.
        foreach (var (seed, user) in created.Where(c => c.Seed.CashId is not null))
        {
            var cash = await db.Cashes.Include(c => c.Assignments)
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == seed.CashId && !c.IsDeleted, ct);
            if (cash is null || cash.IsAssigned(user.Id)) continue;
            cash.AssignUser(user.Id);
        }
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Usuarios semilla creados: {Usuarios}", string.Join(", ", created.Select(c => c.Seed.Username)));
    }
}
