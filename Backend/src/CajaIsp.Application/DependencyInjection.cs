using CajaIsp.Application.Auth;
using CajaIsp.Application.Cashes;
using CajaIsp.Application.Catalogs;
using CajaIsp.Application.Clients;
using CajaIsp.Application.Contracts;
using CajaIsp.Application.Dashboard;
using CajaIsp.Application.Menus;
using CajaIsp.Application.Turns;
using CajaIsp.Application.Users;
using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CajaIsp.Application;

public static class DependencyInjection
{
    /// <summary>Registra validadores y servicios de aplicación.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddOptions<PasswordResetOptions>()
            .Bind(configuration.GetSection(PasswordResetOptions.SectionName))
            .Validate(o => Uri.TryCreate(o.FrontendUrl, UriKind.Absolute, out _), "PasswordReset:FrontendUrl debe ser una URL absoluta.")
            .Validate(o => o.TokenMinutes is > 0 and <= 1440, "PasswordReset:TokenMinutes debe estar entre 1 y 1440.")
            .ValidateOnStart();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IUserBulkService, UserBulkService>();
        services.AddScoped<ICashService, CashService>();
        services.AddScoped<ICashierGuard, CashierGuard>();
        services.AddScoped<ICatalogService, CatalogService>();
        services.AddScoped<IClientService, ClientService>();
        services.AddScoped<IClientBulkService, ClientBulkService>();
        services.AddScoped<IContractService, ContractService>();
        services.AddScoped<ITurnService, TurnService>();
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
