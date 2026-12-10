using FluentValidation;
using Quites.Domain.Groups;

namespace Quites.Application.Groups;

public sealed class CreateGroupRequestValidator : AbstractValidator<CreateGroupRequest>
{
    public CreateGroupRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(Group.MaxNameLength);
        RuleFor(r => r.Currency!).SupportedCurrency().When(r => r.Currency is not null);
    }
}

public sealed class UpdateGroupRequestValidator : AbstractValidator<UpdateGroupRequest>
{
    public UpdateGroupRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(Group.MaxNameLength);
        RuleFor(r => r.Currency!).SupportedCurrency().When(r => r.Currency is not null);
    }
}

internal static class CurrencyRules
{
    public static IRuleBuilderOptions<T, string> SupportedCurrency<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().Must(Currencies.IsSupported).WithMessage("Choose a supported currency.");
}

public sealed class AddMemberRequestValidator : AbstractValidator<AddMemberRequest>
{
    public AddMemberRequestValidator()
    {
        RuleFor(r => r.Email).NotEmpty().EmailAddress();
    }
}

public sealed class TransferOwnershipRequestValidator : AbstractValidator<TransferOwnershipRequest>
{
    public TransferOwnershipRequestValidator()
    {
        RuleFor(r => r.UserId).NotEmpty();
    }
}
