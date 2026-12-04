using CajaIsp.Application.Clients;
using CajaIsp.Domain.Entities;
using FluentValidation;

namespace CajaIsp.Application.Contracts;

/// <summary>
/// Contratar servicio: datos del cliente + servicio + forma de pago. Se envía <c>ClientId</c> si el cliente ya
/// existe (se buscó por identificación) o <c>Client</c> con sus datos personales para registrarlo en la misma operación.
/// </summary>
public record CreateContractRequest(int? ClientId, CreateClientRequest? Client, int ServiceId, int PaymentMethodId, int Months = 12);

public record ChangeServiceRequest(int ServiceId);

public record ChangePaymentMethodRequest(int PaymentMethodId);

/// <summary>Si no se envía <c>Amount</c> se cobra el precio mensual del servicio.</summary>
public record RegisterPaymentRequest(decimal? Amount);

public record ContractQuery(int Page = 1, int PageSize = 10, int? ClientId = null, string? Identification = null, string? Status = null);

public record ContractResponse(
    int Id,
    int ClientId,
    string ClientIdentification,
    string ClientName,
    int ServiceId,
    string ServiceName,
    int SpeedMbps,
    decimal Price,
    IReadOnlyList<string> Devices,
    string Status,
    string StatusDescription,
    int PaymentMethodId,
    string PaymentMethod,
    DateTime StartDate,
    DateTime EndDate);

public record PaymentResponse(int Id, int ContractId, int ClientId, decimal Amount, DateTime PaymentDate);

internal static class ContractMapping
{
    public static ContractResponse ToResponse(this Contract c) => new(
        c.Id,
        c.ClientId,
        c.Client?.Identification ?? string.Empty,
        c.Client is null ? string.Empty : $"{c.Client.Names} {c.Client.Lastnames}",
        c.ServiceId,
        c.Service?.Name ?? string.Empty,
        c.Service?.SpeedMbps ?? 0,
        c.Service?.Price ?? 0,
        c.Service?.Devices.Select(d => d.Name).ToList() ?? [],
        c.StatusId,
        c.Status?.Description ?? string.Empty,
        c.PaymentMethodId,
        c.PaymentMethod?.Description ?? string.Empty,
        c.StartDate,
        c.EndDate);

    public static PaymentResponse ToResponse(this Payment p) => new(p.Id, p.ContractId, p.ClientId, p.Amount, p.PaymentDate);
}

public class CreateContractRequestValidator : AbstractValidator<CreateContractRequest>
{
    public CreateContractRequestValidator(IValidator<CreateClientRequest> clientValidator)
    {
        RuleFor(x => x)
            .Must(x => x.ClientId is not null ^ x.Client is not null)
            .OverridePropertyName("Client")
            .WithMessage("Indique el cliente existente (clientId) o los datos del cliente nuevo (client), no ambos.");
        RuleFor(x => x.ClientId).GreaterThan(0).When(x => x.ClientId is not null).WithMessage("El cliente no es válido.");
        RuleFor(x => x.Client!).SetValidator(clientValidator).When(x => x.Client is not null);
        RuleFor(x => x.ServiceId).GreaterThan(0).WithMessage("Seleccione un servicio.");
        RuleFor(x => x.PaymentMethodId).GreaterThan(0).WithMessage("Seleccione una forma de pago.");
        RuleFor(x => x.Months).InclusiveBetween(1, 36).WithMessage("La duración del contrato debe estar entre 1 y 36 meses.");
    }
}

public class ChangeServiceRequestValidator : AbstractValidator<ChangeServiceRequest>
{
    public ChangeServiceRequestValidator() =>
        RuleFor(x => x.ServiceId).GreaterThan(0).WithMessage("Seleccione el nuevo servicio.");
}

public class ChangePaymentMethodRequestValidator : AbstractValidator<ChangePaymentMethodRequest>
{
    public ChangePaymentMethodRequestValidator() =>
        RuleFor(x => x.PaymentMethodId).GreaterThan(0).WithMessage("Seleccione la nueva forma de pago.");
}

public class RegisterPaymentRequestValidator : AbstractValidator<RegisterPaymentRequest>
{
    public RegisterPaymentRequestValidator() =>
        RuleFor(x => x.Amount!.Value)
            .GreaterThan(0).WithMessage("El monto del pago debe ser mayor a 0.")
            .LessThanOrEqualTo(99_999_999.99m).WithMessage("El monto del pago es demasiado alto.")
            .When(x => x.Amount is not null)
            .OverridePropertyName(nameof(RegisterPaymentRequest.Amount));
}
