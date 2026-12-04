using CajaIsp.Application.Common.Validation;
using CajaIsp.Domain;
using CajaIsp.Domain.Rules;
using FluentValidation;

namespace CajaIsp.Application.Users;

internal static class UserRules
{
    public static readonly string[] AssignableRoles = [Roles.Gestor, Roles.Cajero];

    public static IRuleBuilderOptions<T, string> ValidPersonName<T>(this IRuleBuilder<T, string> rule, string field) => rule
        .NotEmpty().WithMessage($"{field} es obligatorio.")
        .MaximumLength(50).WithMessage($"{field} no puede superar 50 caracteres.");

    public static IRuleBuilderOptions<T, string> ValidIdentification<T>(this IRuleBuilder<T, string> rule) => rule
        .NotEmpty().WithMessage("La identificación es obligatoria.")
        .Must(DomainRules.IsValidIdentification).WithMessage(DomainRules.Messages.IdentificationFormat);

    public static IRuleBuilderOptions<T, string> ValidAssignableRole<T>(this IRuleBuilder<T, string> rule) => rule
        .NotEmpty().WithMessage("El rol es obligatorio.")
        .Must(r => r is not null && AssignableRoles.Contains(r.Trim().ToUpperInvariant())).WithMessage("El rol debe ser GESTOR o CAJERO.");
}

public class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.Username).ValidUsername();
        RuleFor(x => x.Password).ValidPassword();
        RuleFor(x => x.Names).ValidPersonName("Los nombres");
        RuleFor(x => x.Lastnames).ValidPersonName("Los apellidos");
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Identification).ValidIdentification();
        RuleFor(x => x.Role).ValidAssignableRole();
    }
}

public class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.Names).ValidPersonName("Los nombres");
        RuleFor(x => x.Lastnames).ValidPersonName("Los apellidos");
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Identification).ValidIdentification();
        RuleFor(x => x.Role).ValidAssignableRole();
    }
}

public class ChangeUserStatusRequestValidator : AbstractValidator<ChangeUserStatusRequest>
{
    public ChangeUserStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty().WithMessage("El estado es obligatorio.")
            .Must(s => s?.Trim().ToUpperInvariant() is UserStatuses.Active or UserStatuses.Inactive or UserStatuses.Blocked)
            .WithMessage("El estado debe ser ACT (activo), INA (inactivo) o BLO (bloqueado).");
    }
}
