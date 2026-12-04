using CajaIsp.Domain.Common;
using CajaIsp.Domain.Rules;

namespace CajaIsp.Domain.Entities;

/// <summary>Tabla <c>cash</c>. Agrega las asignaciones de cajeros (<c>usercash</c>, máx. 2).</summary>
public class Cash : AuditableEntity
{
    private readonly List<UserCash> _assignments = [];

    public string Description { get; private set; } = null!;
    public bool Active { get; private set; }
    public IReadOnlyCollection<UserCash> Assignments => _assignments;

    private Cash() { }

    public static Cash Create(string description)
    {
        if (string.IsNullOrWhiteSpace(description) || description.Length > 50)
            throw new DomainException("La descripción de la caja es obligatoria (máx. 50 caracteres).");
        return new Cash { Description = description.Trim(), Active = true };
    }

    public void Update(string description, bool active)
    {
        if (string.IsNullOrWhiteSpace(description) || description.Length > 50)
            throw new DomainException("La descripción de la caja es obligatoria (máx. 50 caracteres).");
        Description = description.Trim();
        Active = active;
    }

    /// <summary>Asigna un cajero. Requiere que <see cref="Assignments"/> esté cargada (incluye eliminadas lógicamente).</summary>
    public void AssignUser(int userId)
    {
        if (!Active) throw new DomainException("La caja está inactiva.");
        var existing = _assignments.FirstOrDefault(a => a.UserId == userId);
        if (existing is { IsDeleted: false }) throw new DomainException("El cajero ya está asignado a esta caja.", isConflict: true);
        if (_assignments.Count(a => !a.IsDeleted) >= DomainRules.MaxUsersPerCash)
            throw new DomainException($"La caja ya tiene el máximo de {DomainRules.MaxUsersPerCash} cajeros asignados.", isConflict: true);

        if (existing is not null) existing.Restore();
        else _assignments.Add(new UserCash(userId, Id));
    }

    public void UnassignUser(int userId)
    {
        var existing = _assignments.FirstOrDefault(a => a.UserId == userId && !a.IsDeleted)
            ?? throw new DomainException("El cajero no está asignado a esta caja.");
        existing.SoftDelete();
    }

    public bool IsAssigned(int userId) => _assignments.Any(a => a.UserId == userId && !a.IsDeleted);
}

/// <summary>Tabla <c>usercash</c> (PK compuesta user/cash). Se desasigna con eliminación lógica.</summary>
public class UserCash : AuditableEntity
{
    public int UserId { get; private set; }
    public User? User { get; private set; }
    public int CashId { get; private set; }
    public Cash? Cash { get; private set; }

    private UserCash() { }
    internal UserCash(int userId, int cashId) { UserId = userId; CashId = cashId; }
}

/// <summary>
/// Tabla <c>cash_session</c>: un cajero "abre" la caja para operarla. Solo puede haber una sesión
/// abierta por caja (índice único filtrado en BD + validación en el servicio).
/// </summary>
public class CashSession : Entity
{
    public int CashId { get; private set; }
    public Cash? Cash { get; private set; }
    public int UserId { get; private set; }
    public User? User { get; private set; }
    public DateTime OpenedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }

    public bool IsOpen => ClosedAt is null;

    private CashSession() { }

    public static CashSession Open(int cashId, int userId, DateTime now) =>
        new() { CashId = cashId, UserId = userId, OpenedAt = now };

    public void Close(DateTime now)
    {
        if (!IsOpen) throw new DomainException("La sesión de caja ya está cerrada.");
        ClosedAt = now;
    }
}
