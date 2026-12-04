using CajaIsp.Domain.Repositories;
using CajaIsp.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CajaIsp.Api.Infrastructure;

public static class AuthenticationSetup
{
    /// <summary>
    /// JwtBearer que descifra el JWE y valida la firma con las claves de configuración.
    /// Toda ruta exige autenticación salvo las marcadas con [AllowAnonymous].
    /// </summary>
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                bearer.MapInboundClaims = false; // conservar sub, username, role, cash_id tal cual
                bearer.TokenValidationParameters = jwt.Value.CreateValidationParameters();
                bearer.Events = new JwtBearerEvents
                {
                    OnTokenValidated = ValidateSessionAsync,
                    OnChallenge = WriteChallengeAsync,
                    OnForbidden = WriteForbiddenAsync,
                };
            });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        return services;
    }

    /// <summary>
    /// El token sigue siendo válido criptográficamente tras un logout o un bloqueo; se verifica en BD que
    /// el usuario siga activo y con sesión abierta para que esos cambios surtan efecto de inmediato.
    /// </summary>
    private static async Task ValidateSessionAsync(TokenValidatedContext context)
    {
        var sub = context.Principal?.FindFirst(JwtClaimNames.Subject)?.Value;
        if (!int.TryParse(sub, out var userId))
        {
            context.Fail("Token sin identificador de usuario.");
            return;
        }

        var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
        if (!await users.HasActiveSessionAsync(userId, context.HttpContext.RequestAborted))
        {
            var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Autenticacion");
            logger.LogWarning("Token rechazado: el usuario Id={UserId} cerró sesión o ya no está activo", userId);
            context.Fail("La sesión fue cerrada o el usuario ya no está activo.");
        }
    }

    private static async Task WriteChallengeAsync(JwtBearerChallengeContext context)
    {
        context.HandleResponse();
        var detail = context.AuthenticateFailure switch
        {
            SecurityTokenExpiredException => "La sesión expiró. Inicie sesión nuevamente.",
            null => "Debe iniciar sesión para acceder a este recurso.",
            _ => "La sesión no es válida. Inicie sesión nuevamente.",
        };
        if (context.AuthenticateFailure is { } failure and not SecurityTokenExpiredException)
        {
            var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Autenticacion");
            logger.LogWarning("Autenticación fallida en {Ruta}: {Motivo}", context.Request.Path.Value, failure.Message);
        }

        // HandleResponse() suprime la cabecera por defecto; RFC 6750 exige WWW-Authenticate en el 401.
        context.Response.Headers.WWWAuthenticate = context.AuthenticateFailure is null
            ? "Bearer"
            : "Bearer error=\"invalid_token\"";
        await WriteProblemAsync(context.HttpContext, StatusCodes.Status401Unauthorized, "No autenticado", detail);
    }

    private static async Task WriteForbiddenAsync(ForbiddenContext context)
    {
        var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Autenticacion");
        logger.LogWarning("Acceso denegado a {Ruta} para el usuario {Username} con rol {Rol}",
            context.Request.Path.Value,
            context.Principal?.FindFirst(JwtClaimNames.Username)?.Value,
            context.Principal?.FindFirst(JwtClaimNames.Role)?.Value);
        await WriteProblemAsync(context.HttpContext, StatusCodes.Status403Forbidden, "Acceso denegado",
            "No tiene permisos para realizar esta acción.");
    }

    private static async Task WriteProblemAsync(HttpContext http, int status, string title, string detail)
    {
        http.Response.StatusCode = status;
        var problems = http.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problems.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Instance = http.Request.Path,
                Extensions = { ["traceId"] = http.TraceIdentifier },
            },
        });
    }
}
