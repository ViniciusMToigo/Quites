using FluentValidation;
using Quites.Domain.Users;

namespace Quites.Application.Auth;

public sealed class VerifyEmailRequestValidator : AbstractValidator<VerifyEmailRequest>
{
    public VerifyEmailRequestValidator()
    {
        RuleFor(r => r.Email).NotEmpty().EmailAddress().MaximumLength(User.MaxEmailLength);
        RuleFor(r => r.Code).NotEmpty().Matches(@"^\s*\d{6}\s*$").WithMessage("The code has 6 digits.");
    }
}

public sealed class EmailRequestValidator : AbstractValidator<EmailRequest>
{
    public EmailRequestValidator()
    {
        RuleFor(r => r.Email).NotEmpty().EmailAddress().MaximumLength(User.MaxEmailLength);
    }
}

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(r => r.Email).NotEmpty().EmailAddress().MaximumLength(User.MaxEmailLength);
        RuleFor(r => r.Code).NotEmpty().Matches(@"^\s*\d{6}\s*$").WithMessage("The code has 6 digits.");
        RuleFor(r => r.NewPassword).StrongPassword();
    }
}
