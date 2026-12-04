using CajaIsp.Application.Auth;
using CajaIsp.Application.Common.Import;
using CajaIsp.Application.Dashboard;
using CajaIsp.Application.Common.Security;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Repositories;
using CajaIsp.Infrastructure.Email;
using CajaIsp.Infrastructure.Import;
using CajaIsp.Infrastructure.Repositories;
using CajaIsp.Infrastructure.Security;
using CajaIsp.Infrastructure.Persistence;
using CajaIsp.Infrastructure.Persistence.Interceptors;
using CajaIsp.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CajaIsp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Falta la cadena de conexión 'ConnectionStrings:Default'.");

        services.AddSingleton(TimeProvider.System);

        // Seguridad: claves desde configuración. Se validan al arrancar (fallo inmediato si faltan o son inválidas).
        services.AddOptions<EncryptionOptions>()
            .Bind(configuration.GetSection(EncryptionOptions.SectionName))
            .Validate(o => TryDecode(o.Key) && TryDecode(o.HmacKey),
                "Encryption:Key y Encryption:HmacKey son obligatorias: 32 bytes en base64 cada una.")
            .Validate(o => o.Key != o.HmacKey, "Encryption:Key y Encryption:HmacKey deben ser distintas.")
            .ValidateOnStart();
        services.AddOptions<SeedOptions>().Bind(configuration.GetSection(SeedOptions.SectionName));
        services.AddSingleton<IFieldEncryptor, AesGcmFieldEncryptor>();
        services.AddSingleton<ISensitiveDataHasher, HmacSensitiveDataHasher>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();

        // JWT firmado + cifrado (JWE).
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .Validate(o => o.IsValid(out _), "Configuración Jwt inválida: revise SigningKey (≥64 bytes base64), EncryptionKey (32 bytes base64), Issuer, Audience y ExpirationMinutes.")
            .ValidateOnStart();
        services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

        // Correo (Mailpit en desarrollo).
        services.AddOptions<SmtpOptions>().Bind(configuration.GetSection(SmtpOptions.SectionName));
        services.AddScoped<IEmailSender, SmtpEmailSender>();

        // Repositorios.
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICashSessionRepository, CashSessionRepository>();
        services.AddScoped<IMenuRepository, MenuRepository>();
        services.AddScoped<ICashRepository, CashRepository>();
        services.AddScoped<IClientRepository, ClientRepository>();
        services.AddScoped<IContractRepository, ContractRepository>();
        services.AddScoped<ICatalogRepository, CatalogRepository>();
        services.AddScoped<ITurnRepository, TurnRepository>();

        // Indicadores (función y SP de SQL Server).
        services.AddScoped<IDashboardQueries, DashboardQueries>();

        // Carga masiva (.xlsx / .csv).
        services.AddSingleton<ITabularFileReader, TabularFileReader>();

        services.AddScoped<AuditSaveChangesInterceptor>();

        services.AddDbContext<CajaIspDbContext>((sp, options) =>
        {
            options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(5));
            options.AddInterceptors(sp.GetRequiredService<AuditSaveChangesInterceptor>());
            // Las navegaciones requeridas hacia entidades con filtro de eliminación lógica son intencionales.
            options.ConfigureWarnings(w => w.Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
        });
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<CajaIspDbContext>());

        return services;
    }

    private static bool TryDecode(string? base64)
    {
        if (string.IsNullOrWhiteSpace(base64)) return false;
        var buffer = new byte[64];
        return Convert.TryFromBase64String(base64, buffer, out var written) && written == 32;
    }
}
