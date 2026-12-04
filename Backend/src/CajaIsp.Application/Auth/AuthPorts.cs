using CajaIsp.Domain.Entities;

namespace CajaIsp.Application.Auth;

/// <summary>Emite el JWT firmado y cifrado (JWE). Implementado en Infrastructure.</summary>
public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAt) Generate(User user, string roleName, int? cashId);
}

/// <summary>Envío de correos (SMTP → Mailpit en desarrollo).</summary>
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default);
}

/// <summary>Configuración de la recuperación de contraseña (sección "PasswordReset").</summary>
public sealed class PasswordResetOptions
{
    public const string SectionName = "PasswordReset";

    /// <summary>URL base del frontend; el enlace del correo es {FrontendUrl}/reset-password?token=...</summary>
    public string FrontendUrl { get; set; } = "http://localhost:4200";

    public int TokenMinutes { get; set; } = 30;
}
