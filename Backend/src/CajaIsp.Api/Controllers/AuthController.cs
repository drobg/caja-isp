using CajaIsp.Application.Auth;
using CajaIsp.Application.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CajaIsp.Api.Controllers;

/// <summary>Autenticación: login con JWE, datos del usuario, logout y recuperación de contraseña.</summary>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController(IAuthService auth, ICurrentUser currentUser) : ControllerBase
{
    /// <summary>
    /// Inicia sesión. 400 campos vacíos; 401 usuario o contraseña incorrectos;
    /// 403 credenciales correctas pero usuario pendiente de aprobación o inactivo;
    /// 423 usuario bloqueado (también al 3er intento fallido, que lo bloquea).
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status423Locked)]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct) =>
        Ok(await auth.LoginAsync(request, ct));

    /// <summary>Datos del usuario autenticado (el token es JWE y el frontend no puede leer sus claims).</summary>
    [HttpGet("me")]
    [ProducesResponseType<MeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<MeResponse>> Me(CancellationToken ct) =>
        Ok(await auth.GetMeAsync(currentUser.UserId!.Value, ct));

    /// <summary>Cierra la sesión: el token deja de ser aceptado aunque no haya expirado.</summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await auth.LogoutAsync(currentUser.UserId!.Value, ct);
        return NoContent();
    }

    /// <summary>Envía un enlace de recuperación al correo (Mailpit en desarrollo). Respuesta igual exista o no el correo.</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<MessageResponse>> ForgotPassword(ForgotPasswordRequest request, CancellationToken ct) =>
        Ok(await auth.ForgotPasswordAsync(request, ct));

    /// <summary>Restablece la contraseña con el token recibido por correo (vigencia 30 min, un solo uso).</summary>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [ProducesResponseType<MessageResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MessageResponse>> ResetPassword(ResetPasswordRequest request, CancellationToken ct) =>
        Ok(await auth.ResetPasswordAsync(request, ct));
}
