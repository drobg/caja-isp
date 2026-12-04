using CajaIsp.Application.Common.Validation;
using CajaIsp.Application.Users;
using CajaIsp.Domain.Entities;
using CajaIsp.Domain.Rules;
using FluentValidation;

namespace CajaIsp.Application.Clients;

public record CreateClientRequest(
    string Names,
    string Lastnames,
    string Identification,
    string Email,
    string PhoneNumber,
    string Address,
    string ReferenceAddress);

/// <summary>La identificación no se edita: es la clave de negocio del cliente.</summary>
public record UpdateClientRequest(
    string Names,
    string Lastnames,
    string Email,
    string PhoneNumber,
    string Address,
    string ReferenceAddress);

public record ChangeClientStatusRequest(bool IsActive);

public record ClientQuery(int Page = 1, int PageSize = 10, string? Search = null, bool? IsActive = null);

public record ClientResponse(
    int Id,
    string Names,
    string Lastnames,
    string Identification,
    string Email,
    string PhoneNumber,
    string Address,
    string ReferenceAddress,
    bool IsActive,
    DateTime CreatedAt);

internal static class ClientMapping
{
    public static ClientResponse ToResponse(this Client c) => new(c.Id, c.Names, c.Lastnames, c.Identification,
        c.Email, c.PhoneNumber, c.Address, c.ReferenceAddress, c.IsActive, c.CreatedAt);
}

internal static class ClientRules
{
    public static IRuleBuilderOptions<T, string> ValidPhone<T>(this IRuleBuilder<T, string> rule) => rule
        .NotEmpty().WithMessage("El teléfono es obligatorio.")
        .Must(DomainRules.IsValidPhone).WithMessage(DomainRules.Messages.PhoneFormat);

    public static IRuleBuilderOptions<T, string> ValidAddress<T>(this IRuleBuilder<T, string> rule, string message) => rule
        .NotEmpty().WithMessage(message)
        .Must(DomainRules.IsValidAddress).WithMessage(message);
}

public class CreateClientRequestValidator : AbstractValidator<CreateClientRequest>
{
    public CreateClientRequestValidator()
    {
        RuleFor(x => x.Names).ValidPersonName("Los nombres");
        RuleFor(x => x.Lastnames).ValidPersonName("Los apellidos");
        RuleFor(x => x.Identification).ValidIdentification();
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.PhoneNumber).ValidPhone();
        RuleFor(x => x.Address).ValidAddress(DomainRules.Messages.AddressLength);
        RuleFor(x => x.ReferenceAddress).ValidAddress(DomainRules.Messages.ReferenceLength);
    }
}

public class UpdateClientRequestValidator : AbstractValidator<UpdateClientRequest>
{
    public UpdateClientRequestValidator()
    {
        RuleFor(x => x.Names).ValidPersonName("Los nombres");
        RuleFor(x => x.Lastnames).ValidPersonName("Los apellidos");
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.PhoneNumber).ValidPhone();
        RuleFor(x => x.Address).ValidAddress(DomainRules.Messages.AddressLength);
        RuleFor(x => x.ReferenceAddress).ValidAddress(DomainRules.Messages.ReferenceLength);
    }
}
