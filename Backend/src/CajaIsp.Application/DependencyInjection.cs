using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CajaIsp.Application;

public static class DependencyInjection
{
    /// <summary>Registra validadores y servicios de aplicación (los servicios se agregan por slice).</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        return services;
    }
}
