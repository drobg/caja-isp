namespace CajaIsp.Application.Common;

/// <summary>
/// El usuario está autenticado y el recurso existe, pero no tiene permiso sobre él
/// (p. ej. un cajero operando una caja que no tiene asignada). El middleware la traduce a 403.
/// </summary>
public sealed class ForbiddenException(string message) : Exception(message);
