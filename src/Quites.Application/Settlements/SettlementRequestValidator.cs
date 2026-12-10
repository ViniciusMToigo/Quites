using FluentValidation;

namespace Quites.Application.Settlements;

/// <summary>Friendly per-field errors. The domain enforces the same rules (and the currency's decimals) on its own.</summary>
public sealed class SettlementRequestValidator : AbstractValidator<SettlementRequest>
{
    public SettlementRequestValidator()
    {
        RuleFor(r => r.FromUserId).NotEmpty();

        RuleFor(r => r.ToUserId)
            .NotEmpty()
            .NotEqual(r => r.FromUserId).WithMessage("A member can't pay themselves.");

        RuleFor(r => r.Amount)
            .GreaterThan(0m)
            .Must(amount => decimal.Round(amount, 2) == amount)
            .WithMessage("Amount cannot have more than two decimal places.");

        RuleFor(r => r.Date).NotEmpty();
    }
}
