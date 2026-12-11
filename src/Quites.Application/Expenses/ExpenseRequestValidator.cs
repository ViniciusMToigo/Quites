using FluentValidation;
using Quites.Domain.Expenses;

namespace Quites.Application.Expenses;

/// <summary>
/// Friendly per-field errors for the API. The domain enforces the same invariants on its own,
/// so an entity can never end up invalid even if a caller skips this validator.
/// </summary>
public sealed class ExpenseRequestValidator : AbstractValidator<ExpenseRequest>
{
    public ExpenseRequestValidator()
    {
        RuleFor(r => r.Description)
            .NotEmpty()
            .MaximumLength(Expense.MaxDescriptionLength);

        RuleFor(r => r.Amount)
            .GreaterThan(0m)
            .Must(amount => decimal.Round(amount, 2) == amount)
            .WithMessage("Amount cannot have more than two decimal places.");

        RuleFor(r => r.Date)
            .NotEmpty();

        RuleFor(r => r.PaidByUserId)
            .NotEmpty();

        RuleFor(r => r.Category)
            .Must(ExpenseCategories.IsValid)
            .When(r => r.Category is not null)
            .WithMessage("Unknown expense category.");

        RuleFor(r => r.Split!)
            .SetValidator(new ExpenseSplitRequestValidator())
            .When(r => r.Split is not null);
    }
}

/// <summary>
/// The shape of a split. Whether the amounts or percentages add up, and who is a member, is checked
/// by the domain (it needs the expense total and the group).
/// </summary>
public sealed class ExpenseSplitRequestValidator : AbstractValidator<ExpenseSplitRequest>
{
    public ExpenseSplitRequestValidator()
    {
        RuleFor(s => s.Method).IsInEnum();

        RuleFor(s => s.Participants)
            .NotEmpty()
            .WithMessage("Choose at least one person to split the expense with.")
            .Must(parts => parts.Select(p => p.UserId).Distinct().Count() == parts.Count)
            .WithMessage("Each person can only appear once in a split.")
            .When(s => s.Participants is not null);

        RuleFor(s => s.Participants).NotNull();

        RuleForEach(s => s.Participants).ChildRules(part =>
        {
            part.RuleFor(p => p.UserId).NotEmpty();
        });

        RuleForEach(s => s.Participants)
            .Must(p => p.Value is > 0m && decimal.Round(p.Value.Value, 2) == p.Value.Value)
            .WithMessage("Each person needs a value greater than zero, with at most two decimal places.")
            .When(s => s.Method != SplitMethod.Equal);
    }
}
