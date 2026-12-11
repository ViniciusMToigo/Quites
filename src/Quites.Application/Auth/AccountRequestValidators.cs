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

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(User.MaxNameLength);
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(r => r.CurrentPassword).NotEmpty();
        RuleFor(r => r.NewPassword).StrongPassword();
    }
}

public sealed class UpdatePixKeyRequestValidator : AbstractValidator<UpdatePixKeyRequest>
{
    public UpdatePixKeyRequestValidator()
    {
        RuleFor(r => r.PixKey)
            .Must(PixKeys.IsValid)
            .When(r => !string.IsNullOrWhiteSpace(r.PixKey))
            .WithMessage("The Pix key is not valid.");
    }
}

public sealed class DeleteAccountRequestValidator : AbstractValidator<DeleteAccountRequest>
{
    public DeleteAccountRequestValidator()
    {
        RuleFor(r => r.Password).NotEmpty();
    }
}
