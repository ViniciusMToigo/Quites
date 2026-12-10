using FluentValidation;
using Quites.Domain.Users;

namespace Quites.Application.Auth;

/// <summary>Input validation: returns friendly, per-field errors before any business rule runs.</summary>
public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;

    public RegisterRequestValidator()
    {
        RuleFor(r => r.Name)
            .NotEmpty()
            .MaximumLength(User.MaxNameLength);

        RuleFor(r => r.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(User.MaxEmailLength);

        RuleFor(r => r.Password).StrongPassword();
    }
}

internal static class PasswordRules
{
    /// <summary>The password policy, shared by sign-up and password reset.</summary>
    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .MinimumLength(RegisterRequestValidator.MinPasswordLength)
            .MaximumLength(RegisterRequestValidator.MaxPasswordLength)
            .Matches("[A-Z]").WithMessage("Password must contain at least one upper-case letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lower-case letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one digit.");
}
