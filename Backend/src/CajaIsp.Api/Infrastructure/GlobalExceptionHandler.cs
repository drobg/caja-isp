using CajaIsp.Application.Common;
using CajaIsp.Domain.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CajaIsp.Api.Infrastructure;

/// <summary>
/// Middleware global de errores: traduce excepciones a <see cref="ProblemDetails"/> y las registra en Serilog.
/// Es el ÚNICO punto que registra excepciones: Warning sin stack trace para negocio/validación (las de
/// autenticación ya las registra AuthService como Warning) y Error con stack trace solo para fallos inesperados.
/// El log propio de ExceptionHandlerMiddleware se silencia en appsettings para no duplicar.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var path = context.Request.Path.Value;
        ProblemDetails problem;

        switch (exception)
        {
            case ValidationException validation:
                logger.LogWarning("Validación fallida en {Ruta}: {Errores}", path,
                    string.Join(" | ", validation.Errors.Select(e => e.ErrorMessage)));
                var errors = validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
                problem = new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Datos inválidos",
                    Detail = "Uno o más campos no cumplen las validaciones.",
                };
                break;

            case DomainException domain:
                logger.LogWarning("Regla de negocio violada en {Ruta}: {Mensaje}", path, domain.Message);
                problem = new ProblemDetails
                {
                    Status = domain.IsConflict ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest,
                    Title = domain.IsConflict ? "Conflicto" : "Regla de negocio",
                    Detail = domain.Message,
                };
                break;

            case NotFoundException notFound:
                logger.LogWarning("Recurso no encontrado en {Ruta}: {Mensaje}", path, notFound.Message);
                problem = new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "No encontrado", Detail = notFound.Message };
                break;

            case AccountLockedException locked:
                // Ya registrado como warning en AuthService.
                problem = new ProblemDetails { Status = StatusCodes.Status423Locked, Title = "Usuario bloqueado", Detail = locked.Message };
                break;

            case AccountNotAllowedException notAllowed:
                // Credenciales correctas pero cuenta pendiente/inactiva. Ya registrado en AuthService.
                problem = new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = "Acceso denegado", Detail = notAllowed.Message };
                break;

            case AuthenticationFailedException authFailed:
                // El detalle ya se registró en el servicio; aquí solo la respuesta.
                // RFC 9110: toda respuesta 401 debe indicar el esquema de autenticación.
                context.Response.Headers.WWWAuthenticate = "Bearer";
                problem = new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "No autenticado", Detail = authFailed.Message };
                break;

            case ExternalServiceUnavailableException unavailable:
                logger.LogError("Servicio externo no disponible en {Ruta}: {Mensaje}", path, unavailable.InnerException?.Message ?? unavailable.Message);
                problem = new ProblemDetails { Status = StatusCodes.Status503ServiceUnavailable, Title = "Servicio no disponible", Detail = unavailable.Message };
                break;

            case ForbiddenException forbidden:
                // El motivo ya se registró en el servicio cuando es relevante (p. ej. abrir caja no asignada).
                problem = new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = "Acceso denegado", Detail = forbidden.Message };
                break;

            case UnauthorizedAccessException unauthorized:
                logger.LogWarning("Acceso denegado en {Ruta}: {Mensaje}", path, unauthorized.Message);
                problem = new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = "Acceso denegado", Detail = unauthorized.Message };
                break;

            case DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } }:
                logger.LogWarning("Violación de unicidad en {Ruta}", path);
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Conflicto",
                    Detail = "El registro ya existe o el recurso está siendo usado por otro usuario.",
                };
                break;

            default:
                logger.LogError(exception, "Error no controlado en {Metodo} {Ruta}", context.Request.Method, path);
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Error interno",
                    Detail = "Ocurrió un error inesperado. Intente nuevamente o contacte al administrador.",
                };
                break;
        }

        problem.Instance = path;
        problem.Extensions["traceId"] = context.TraceIdentifier;
        context.Response.StatusCode = problem.Status!.Value;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}
