namespace CajaIsp.Domain.Common;

/// <summary>Regla de negocio violada. El middleware la traduce a 400 (o 409 si es conflicto).</summary>
public class DomainException(string message, bool isConflict = false) : Exception(message)
{
    public bool IsConflict { get; } = isConflict;
}

/// <summary>Recurso inexistente (o eliminado lógicamente). El middleware la traduce a 404.</summary>
public class NotFoundException(string resource, object key)
    : Exception($"{resource} con identificador '{key}' no existe.");
