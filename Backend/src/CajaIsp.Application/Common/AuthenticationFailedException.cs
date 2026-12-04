namespace CajaIsp.Application.Common;

/// <summary>Credenciales inválidas o usuario sin acceso. El middleware la traduce a 401.</summary>
public class AuthenticationFailedException(string message) : Exception(message);

/// <summary>
/// Credenciales correctas pero la cuenta no tiene acceso (pendiente de aprobación o inactiva).
/// El middleware la traduce a 403 Forbidden: el usuario se identificó, pero no está autorizado.
/// </summary>
public sealed class AccountNotAllowedException(string message) : AuthenticationFailedException(message);

/// <summary>Un servicio externo (SMTP) no está disponible. El middleware la traduce a 503.</summary>
public sealed class ExternalServiceUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Usuario bloqueado por intentos fallidos. El middleware la traduce a 423 Locked.</summary>
public sealed class AccountLockedException()
    : AuthenticationFailedException("Usuario bloqueado por superar los intentos permitidos. Recupere su contraseña o contacte al administrador.");
