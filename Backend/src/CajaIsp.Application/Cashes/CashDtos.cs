using FluentValidation;

namespace CajaIsp.Application.Cashes;

public record CreateCashRequest(string Description);

public record UpdateCashRequest(string Description, bool Active);

public record AssignCashierRequest(int UserId);

public record CashUserResponse(int UserId, string Username, string Names, string Lastnames);

/// <summary>Quién opera la caja en este momento (sesión abierta).</summary>
public record CashSessionResponse(int UserId, string Username, DateTime OpenedAt);

public record CashResponse(
    int Id,
    string Description,
    bool Active,
    IReadOnlyList<CashUserResponse> Users,
    CashSessionResponse? OpenSession);

public class CreateCashRequestValidator : AbstractValidator<CreateCashRequest>
{
    public CreateCashRequestValidator()
    {
        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("La descripción de la caja es obligatoria.")
            .MaximumLength(50).WithMessage("La descripción de la caja no puede superar 50 caracteres.");
    }
}

public class UpdateCashRequestValidator : AbstractValidator<UpdateCashRequest>
{
    public UpdateCashRequestValidator()
    {
        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("La descripción de la caja es obligatoria.")
            .MaximumLength(50).WithMessage("La descripción de la caja no puede superar 50 caracteres.");
    }
}

public class AssignCashierRequestValidator : AbstractValidator<AssignCashierRequest>
{
    public AssignCashierRequestValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0).WithMessage("Debe indicar el cajero a asignar.");
    }
}
