using CajaIsp.Domain.Common;
using CajaIsp.Domain.Rules;

namespace CajaIsp.Domain.Entities;

/// <summary>
/// Tabla <c>turn</c>. El código (<c>description</c>, formato XX9999) lo genera el SP
/// <c>sp_generate_turn_code</c> según el tipo de atención.
/// </summary>
public class Turn : AuditableEntity
{
    public string Description { get; private set; } = null!;
    public DateTime Date { get; private set; }
    public int CashId { get; private set; }
    public Cash? Cash { get; private set; }
    public int GestorUserId { get; private set; }
    public string AttentionTypeId { get; private set; } = null!;
    public AttentionType? AttentionType { get; private set; }
    public string Status { get; private set; } = null!;
    public int? AttendedBy { get; private set; }
    public DateTime? AttendedAt { get; private set; }

    private Turn() { }

    public static Turn Create(string code, string attentionTypeId, int cashId, int gestorUserId, DateTime now)
    {
        if (!DomainRules.IsValidTurnCode(code)) throw new DomainException(DomainRules.Messages.TurnCodeFormat);
        if (!code.StartsWith(attentionTypeId, StringComparison.Ordinal))
            throw new DomainException("El prefijo del turno no corresponde al tipo de atención.");
        return new Turn
        {
            Description = code,
            AttentionTypeId = attentionTypeId,
            CashId = cashId,
            GestorUserId = gestorUserId,
            Date = now,
            Status = TurnStatuses.Pending,
        };
    }

    public void Call()
    {
        if (Status != TurnStatuses.Pending) throw new DomainException("Solo se pueden llamar turnos pendientes.");
        Status = TurnStatuses.Called;
    }

    public void MarkAttended(int cashierUserId, DateTime now)
    {
        if (Status is not (TurnStatuses.Pending or TurnStatuses.Called)) throw new DomainException("El turno ya fue atendido o anulado.");
        Status = TurnStatuses.Attended;
        AttendedBy = cashierUserId;
        AttendedAt = now;
    }

    public void Cancel()
    {
        if (Status == TurnStatuses.Attended) throw new DomainException("No se puede anular un turno atendido.");
        Status = TurnStatuses.Cancelled;
    }

    public void Reassign(int cashId)
    {
        if (Status != TurnStatuses.Pending) throw new DomainException("Solo se pueden reasignar turnos pendientes.");
        CashId = cashId;
    }
}

/// <summary>Tabla <c>attention</c>: registro de la atención de un turno a un cliente.</summary>
public class Attention : AuditableEntity
{
    public int TurnId { get; private set; }
    public Turn? Turn { get; private set; }
    public int ClientId { get; private set; }
    public Client? Client { get; private set; }
    public string AttentionTypeId { get; private set; } = null!;
    public AttentionType? AttentionType { get; private set; }
    public int StatusId { get; private set; }
    public AttentionStatus? Status { get; private set; }

    private Attention() { }

    public static Attention Start(Turn turn, int clientId) => new()
    {
        TurnId = turn.Id,
        ClientId = clientId,
        AttentionTypeId = turn.AttentionTypeId,
        StatusId = AttentionStatuses.InProgress,
    };

    public void Complete() => StatusId = AttentionStatuses.Completed;
    public void Cancel() => StatusId = AttentionStatuses.Cancelled;
}
