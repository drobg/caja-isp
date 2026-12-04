using System.Net;
using System.Security.Cryptography;
using CajaIsp.Application.Common;
using CajaIsp.Application.Common.Security;
using CajaIsp.Domain;
using CajaIsp.Domain.Common;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Repositories;
using CajaIsp.Domain.Rules;
using FluentValidation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CajaIsp.Application.Auth;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<MeResponse> GetMeAsync(int userId, CancellationToken ct = default);
    Task LogoutAsync(int userId, CancellationToken ct = default);

    /// <summary>Emite un token nuevo para el usuario (p. ej. tras abrir/cerrar caja, porque cambia cash_id).</summary>
    Task<LoginResponse> IssueTokenAsync(int userId, CancellationToken ct = default);
    Task<MessageResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct = default);
    Task<MessageResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default);
}

public sealed class AuthService(
    IUserRepository users,
    ICashSessionRepository cashSessions,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ISensitiveDataHasher dataHasher,
    IJwtTokenGenerator tokenGenerator,
    IEmailSender emailSender,
    IValidator<LoginRequest> loginValidator,
    IValidator<ForgotPasswordRequest> forgotValidator,
    IValidator<ResetPasswordRequest> resetValidator,
    IOptions<PasswordResetOptions> resetOptions,
    TimeProvider time,
    ILogger<AuthService> logger) : IAuthService
{
    private const string InvalidCredentials = "Usuario o contraseña incorrectos.";
    private const string ForgotPasswordMessage =
        "Si el correo está registrado, recibirá un enlace para restablecer la contraseña.";

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);

        var user = await users.GetByUsernameAsync(DomainRules.NormalizeUsername(request.Username), ct);
        if (user is null)
        {
            logger.LogWarning("Inicio de sesión fallido: el usuario {Username} no existe", request.Username);
            throw new AuthenticationFailedException(InvalidCredentials);
        }

        // Bloqueado (423) se responde antes de verificar la clave: así no se puede seguir probando contraseñas.
        if (user.StatusId == UserStatuses.Blocked)
        {
            logger.LogWarning("Inicio de sesión rechazado: el usuario {Username} (Id={UserId}) está bloqueado", user.Username, user.Id);
            throw new AccountLockedException();
        }

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            // Los intentos solo cuentan para cuentas activas (son las únicas que se pueden bloquear).
            if (user.StatusId != UserStatuses.Active)
            {
                logger.LogWarning("Inicio de sesión fallido: contraseña incorrecta para {Username} (Id={UserId}, estado {Estado})",
                    user.Username, user.Id, user.StatusId);
                throw new AuthenticationFailedException(InvalidCredentials);
            }

            var blocked = user.RegisterFailedLogin();
            await unitOfWork.SaveChangesAsync(ct);

            if (blocked)
            {
                logger.LogWarning("Usuario {Username} (Id={UserId}) BLOQUEADO tras {Intentos} intentos fallidos de inicio de sesión",
                    user.Username, user.Id, user.FailedAttempts);
                throw new AccountLockedException();
            }

            var remaining = DomainRules.MaxFailedLoginAttempts - user.FailedAttempts;
            logger.LogWarning("Inicio de sesión fallido: contraseña incorrecta para {Username} (Id={UserId}), intento {Intento} de {Maximo}",
                user.Username, user.Id, user.FailedAttempts, DomainRules.MaxFailedLoginAttempts);
            throw new AuthenticationFailedException($"{InvalidCredentials} Intentos restantes: {remaining}.");
        }

        // Pendiente/inactivo (403) solo tras validar la clave: sin contraseña no se revela el estado de la cuenta.
        switch (user.StatusId)
        {
            case UserStatuses.Pending:
                logger.LogWarning("Inicio de sesión rechazado: el usuario {Username} (Id={UserId}) está pendiente de aprobación", user.Username, user.Id);
                throw new AccountNotAllowedException("Usuario pendiente de aprobación por un administrador.");
            case UserStatuses.Inactive:
                logger.LogWarning("Inicio de sesión rechazado: el usuario {Username} (Id={UserId}) está inactivo", user.Username, user.Id);
                throw new AccountNotAllowedException("Usuario inactivo. Contacte al administrador.");
        }

        user.RegisterSuccessfulLogin(Now);
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Inicio de sesión exitoso: {Username} (Id={UserId}, rol {Rol})", user.Username, user.Id, user.Role!.Name);
        return await BuildLoginResponseAsync(user, ct);
    }

    public async Task<LoginResponse> IssueTokenAsync(int userId, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(userId, ct) ?? throw new NotFoundException("Usuario", userId);
        return await BuildLoginResponseAsync(user, ct);
    }

    private async Task<LoginResponse> BuildLoginResponseAsync(User user, CancellationToken ct)
    {
        var session = await cashSessions.GetOpenByUserAsync(user.Id, ct);
        var (token, expiresAt) = tokenGenerator.Generate(user, user.Role!.Name, session?.CashId);
        return new LoginResponse(token, "Bearer", expiresAt, ToMe(user, session));
    }

    public async Task<MeResponse> GetMeAsync(int userId, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(userId, ct) ?? throw new NotFoundException("Usuario", userId);
        var session = await cashSessions.GetOpenByUserAsync(userId, ct);
        return ToMe(user, session);
    }

    public async Task LogoutAsync(int userId, CancellationToken ct = default)
    {
        var user = await users.GetByIdAsync(userId, ct) ?? throw new NotFoundException("Usuario", userId);
        user.Logout();

        // Al cerrar sesión se libera la caja: si no, quedaría bloqueada para el otro cajero asignado.
        var cashSession = await cashSessions.GetOpenByUserAsync(userId, ct);
        cashSession?.Close(Now);

        await unitOfWork.SaveChangesAsync(ct);
        logger.LogInformation("Cierre de sesión: {Username} (Id={UserId}){Caja}", user.Username, user.Id,
            cashSession is null ? string.Empty : $"; caja Id={cashSession.CashId} liberada");
    }

    public async Task<MessageResponse> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct = default)
    {
        await forgotValidator.ValidateAndThrowAsync(request, ct);

        // Respuesta idéntica exista o no el correo: no se revela qué cuentas existen.
        var user = await users.GetByEmailHashAsync(dataHasher.HashEmail(request.Email), ct);
        if (user is null)
        {
            logger.LogWarning("Recuperación de contraseña solicitada para un correo no registrado");
            return new MessageResponse(ForgotPasswordMessage);
        }
        if (user.StatusId is UserStatuses.Inactive or UserStatuses.Pending)
        {
            logger.LogWarning("Recuperación de contraseña rechazada: el usuario {Username} (Id={UserId}) está en estado {Estado}",
                user.Username, user.Id, user.StatusId);
            return new MessageResponse(ForgotPasswordMessage);
        }

        var options = resetOptions.Value;
        var token = Base64UrlToken(32);
        user.SetResetToken(dataHasher.HashToken(token), Now.AddMinutes(options.TokenMinutes));
        await unitOfWork.SaveChangesAsync(ct);

        var link = $"{options.FrontendUrl.TrimEnd('/')}/reset-password?token={Uri.EscapeDataString(token)}";
        var body = $"""
            <p>Hola {WebUtility.HtmlEncode(user.Names)},</p>
            <p>Recibimos una solicitud para restablecer la contraseña de su usuario <b>{WebUtility.HtmlEncode(user.Username)}</b>.</p>
            <p><a href="{link}">Restablecer contraseña</a></p>
            <p>El enlace vence en {options.TokenMinutes} minutos. Si no lo solicitó, ignore este correo.</p>
            <p>Caja ISP</p>
            """;
        await emailSender.SendAsync(user.Email, "Recuperación de contraseña - Caja ISP", body, ct);

        logger.LogInformation("Correo de recuperación de contraseña enviado a {Username} (Id={UserId})", user.Username, user.Id);
        return new MessageResponse(ForgotPasswordMessage);
    }

    public async Task<MessageResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default)
    {
        await resetValidator.ValidateAndThrowAsync(request, ct);

        var tokenHash = dataHasher.HashToken(request.Token);
        var user = await users.GetByResetTokenHashAsync(tokenHash, ct);
        if (user is null || !user.IsResetTokenValid(tokenHash, Now))
        {
            logger.LogWarning("Restablecimiento de contraseña con token inválido o vencido");
            throw new DomainException("El enlace de recuperación no es válido o ya venció. Solicite uno nuevo.");
        }

        var wasBlocked = user.StatusId == UserStatuses.Blocked;
        user.ResetPassword(passwordHasher.Hash(request.NewPassword));
        await unitOfWork.SaveChangesAsync(ct);

        logger.LogInformation("Contraseña restablecida para {Username} (Id={UserId}){Desbloqueo}",
            user.Username, user.Id, wasBlocked ? "; usuario desbloqueado" : string.Empty);
        return new MessageResponse("Contraseña actualizada correctamente. Ya puede iniciar sesión.");
    }

    private static MeResponse ToMe(User user, CashSession? session) => new(
        user.Id,
        user.Username,
        user.Names,
        user.Lastnames,
        user.Email,
        user.Identification,
        user.Role!.Name,
        user.StatusId,
        user.Status!.Description,
        user.LastLogin,
        session?.CashId,
        session?.Cash?.Description);

    private static string Base64UrlToken(int bytes) =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(bytes)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
