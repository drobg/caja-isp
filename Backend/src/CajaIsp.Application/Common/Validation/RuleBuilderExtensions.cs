using CajaIsp.Domain.Rules;
using FluentValidation;

namespace CajaIsp.Application.Common.Validation;

/// <summary>Reglas reutilizables con los mismos mensajes que el dominio y el frontend.</summary>
public static class RuleBuilderExtensions
{
    public static IRuleBuilderOptions<T, string> ValidUsername<T>(this IRuleBuilder<T, string> rule) => rule
        .NotEmpty().WithMessage("El nombre de usuario es obligatorio.")
        .Must(DomainRules.IsValidUsernameLength).WithMessage(DomainRules.Messages.UsernameLength)
        .Must(DomainRules.IsValidUsernameFormat).WithMessage(DomainRules.Messages.UsernameFormat);

    public static IRuleBuilderOptions<T, string> ValidPassword<T>(this IRuleBuilder<T, string> rule) => rule
        .NotEmpty().WithMessage("La contraseña es obligatoria.")
        .Must(DomainRules.IsValidPasswordLength).WithMessage(DomainRules.Messages.PasswordLength)
        .Must(DomainRules.IsValidPasswordFormat).WithMessage(DomainRules.Messages.PasswordFormat);

    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilder<T, string> rule) => rule
        .NotEmpty().WithMessage("El correo electrónico es obligatorio.")
        .Must(DomainRules.IsValidEmail).WithMessage(DomainRules.Messages.EmailFormat);
}
