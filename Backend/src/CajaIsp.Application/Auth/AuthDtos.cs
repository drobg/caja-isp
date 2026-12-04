namespace CajaIsp.Application.Auth;

public record LoginRequest(string Username, string Password);

/// <summary>
/// El token es un JWE (claims cifradas): el frontend no puede leerlo, por eso se devuelven
/// los datos del usuario junto al token y existe GET /api/auth/me.
/// </summary>
public record LoginResponse(string AccessToken, string TokenType, DateTime ExpiresAt, MeResponse User);

public record MeResponse(
    int Id,
    string Username,
    string Names,
    string Lastnames,
    string Email,
    string Identification,
    string Role,
    string Status,
    string StatusDescription,
    DateTime? LastLogin,
    int? CashId,
    string? CashDescription);

public record ForgotPasswordRequest(string Email);

public record ResetPasswordRequest(string Token, string NewPassword, string ConfirmPassword);

public record MessageResponse(string Message);
