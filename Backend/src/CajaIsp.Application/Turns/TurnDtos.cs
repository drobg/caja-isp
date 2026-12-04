using CajaIsp.Domain;
using CajaIsp.Domain.Entities;
using FluentValidation;

namespace CajaIsp.Application.Turns;

/// <summary>El GESTOR crea el turno para una caja; el código XX9999 lo genera el SP según el tipo de atención.</summary>
public record CreateTurnRequest(string AttentionTypeId, int CashId);

public record ReassignTurnRequest(int CashId);

/// <summary>El cajero registra la atención del turno a un cliente (buscado por identificación o recién registrado).</summary>
public record AttendTurnRequest(int ClientId);

/// <summary><c>Date</c>: día de negocio (hora de Ecuador); por defecto hoy.</summary>
public record TurnQuery(
    int Page = 1,
    int PageSize = 20,
    DateOnly? Date = null,
    int? CashId = null,
    string? Status = null,
    string? AttentionType = null);

public record TurnResponse(
    int Id,
    string Code,
    DateTime Date,
    int CashId,
    string Cash,
    string AttentionTypeId,
    string AttentionType,
    string Status,
    string StatusDescription,
    int GestorUserId,
    string GestorUsername,
    int? AttendedBy,
    string? AttendedByUsername,
    DateTime? AttendedAt);

internal static class TurnMapping
{
    public static string StatusDescription(string status) => status switch
    {
        TurnStatuses.Pending => "Pendiente",
        TurnStatuses.Called => "Llamado",
        TurnStatuses.Attended => "Atendido",
        TurnStatuses.Cancelled => "Anulado",
        _ => status,
    };

    public static TurnResponse ToResponse(this Turn t, IReadOnlyDictionary<int, string> usernames) => new(
        t.Id,
        t.Description,
        t.Date,
        t.CashId,
        t.Cash?.Description ?? string.Empty,
        t.AttentionTypeId,
        t.AttentionType?.Description ?? string.Empty,
        t.Status,
        StatusDescription(t.Status),
        t.GestorUserId,
        usernames.GetValueOrDefault(t.GestorUserId, string.Empty),
        t.AttendedBy,
        t.AttendedBy is { } by ? usernames.GetValueOrDefault(by) : null,
        t.AttendedAt);
}

public class CreateTurnRequestValidator : AbstractValidator<CreateTurnRequest>
{
    public CreateTurnRequestValidator()
    {
        RuleFor(x => x.AttentionTypeId)
            .NotEmpty().WithMessage("Seleccione el tipo de atención.")
            .Matches("^[A-Za-z]{2}$").WithMessage("El tipo de atención debe tener 2 letras (AC, PS, CS, CF, CC).");
        RuleFor(x => x.CashId).GreaterThan(0).WithMessage("Seleccione la caja.");
    }
}

public class ReassignTurnRequestValidator : AbstractValidator<ReassignTurnRequest>
{
    public ReassignTurnRequestValidator() =>
        RuleFor(x => x.CashId).GreaterThan(0).WithMessage("Seleccione la caja.");
}

public class AttendTurnRequestValidator : AbstractValidator<AttendTurnRequest>
{
    public AttendTurnRequestValidator() =>
        RuleFor(x => x.ClientId).GreaterThan(0).WithMessage("Seleccione el cliente atendido.");
}
