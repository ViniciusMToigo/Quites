using FluentValidation;
using Quites.Application.Abstractions.Demo;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Abstractions.Security;
using Quites.Application.Common.Exceptions;
using Quites.Application.Users;
using Quites.Domain.Users;

namespace Quites.Application.Auth;

public sealed class AuthService(
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    IDemoSandbox demoSandbox,
    EmailCodes emailCodes,
    RefreshTokens refreshTokens,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator,
    IValidator<VerifyEmailRequest> verifyValidator,
    IValidator<EmailRequest> emailValidator,
    IValidator<ResetPasswordRequest> resetValidator,
    IValidator<UpdateProfileRequest> profileValidator,
    IValidator<ChangePasswordRequest> changePasswordValidator,
    IValidator<UpdatePixKeyRequest> pixKeyValidator) : IAuthService
{
    public async Task<RegistrationResponse> RegisterAsync(
        RegisterRequest request, string? language, CancellationToken cancellationToken)
    {
        await registerValidator.ValidateAndThrowAsync(request, cancellationToken);

        var email = User.NormalizeEmail(request.Email);
        var user = await users.GetByEmailAsync(email, cancellationToken);

        if (user is null)
        {
            user = User.Create(request.Name, email, passwordHasher.Hash(request.Password));
            users.Add(user);
        }
        else if (!user.EmailConfirmed && !user.IsDemo)
        {
            // Signing up again before confirming (a typo in the name, a lost code): nobody could log in
            // to this account yet, so it simply starts over with the new details.
            user.Rename(request.Name);
            user.ChangePasswordHash(passwordHasher.Hash(request.Password));
        }
        else
        {
            throw new ConflictException("An account with this email already exists.");
        }

        // The unique index on Users.Email is the real guarantee against two sign-ups racing.
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await emailCodes.SendAsync(user, OneTimeCodePurpose.EmailVerification, language, cancellationToken);

        return new RegistrationResponse(user.Email);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, string? language, CancellationToken cancellationToken)
    {
        await loginValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await users.GetByEmailAsync(User.NormalizeEmail(request.Email), cancellationToken);

        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new InvalidCredentialsException();
        }

        if (!user.EmailConfirmed)
        {
            await emailCodes.SendAsync(user, OneTimeCodePurpose.EmailVerification, language, cancellationToken);
            throw new EmailNotConfirmedException();
        }

        return await CreateResponseAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken)
    {
        await verifyValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await FindAsync(request.Email, cancellationToken) ?? throw new InvalidCodeException();
        await emailCodes.UseAsync(user, OneTimeCodePurpose.EmailVerification, request.Code, cancellationToken);

        user.ConfirmEmail();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await CreateResponseAsync(user, cancellationToken);
    }

    public async Task ResendVerificationAsync(EmailRequest request, string? language, CancellationToken cancellationToken)
    {
        await emailValidator.ValidateAndThrowAsync(request, cancellationToken);

        // Unknown or already confirmed: nothing to send, and the answer is the same either way.
        var user = await FindAsync(request.Email, cancellationToken);
        if (user is { EmailConfirmed: false })
        {
            await emailCodes.SendAsync(user, OneTimeCodePurpose.EmailVerification, language, cancellationToken);
        }
    }

    public async Task ForgotPasswordAsync(EmailRequest request, string? language, CancellationToken cancellationToken)
    {
        await emailValidator.ValidateAndThrowAsync(request, cancellationToken);

        // Same answer for an unknown e-mail, so nobody can find out who has an account. Demo people have
        // made-up addresses and no password to recover.
        var user = await FindAsync(request.Email, cancellationToken);
        if (user is { IsDemo: false })
        {
            await emailCodes.SendAsync(user, OneTimeCodePurpose.PasswordReset, language, cancellationToken);
        }
    }

    public async Task<AuthResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await resetValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await FindAsync(request.Email, cancellationToken);
        if (user is null || user.IsDemo)
        {
            throw new InvalidCodeException();
        }

        await emailCodes.UseAsync(user, OneTimeCodePurpose.PasswordReset, request.Code, cancellationToken);

        user.ChangePasswordHash(passwordHasher.Hash(request.NewPassword));
        // The code arrived in their inbox, so the e-mail is theirs too.
        user.ConfirmEmail();
        // Whoever knew the old password is logged out everywhere.
        await refreshTokens.RevokeAllAsync(user.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await CreateResponseAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> StartDemoAsync(CancellationToken cancellationToken)
    {
        var alice = await demoSandbox.CreateAsync(cancellationToken);
        return await CreateResponseAsync(alice, cancellationToken);
    }

    public async Task EndDemoAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken);

        // Only demo copies are ever deleted; for a real account this does nothing.
        if (user?.DemoSandboxId is Guid sandboxId)
        {
            await demoSandbox.DeleteAsync(sandboxId, cancellationToken);
        }
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken)
    {
        var userId = await refreshTokens.UseAsync(request.RefreshToken, cancellationToken);
        var user = await users.GetByIdAsync(userId, cancellationToken);
        if (user is null || user.IsDeleted)
        {
            throw new InvalidRefreshTokenException();
        }

        return await CreateResponseAsync(user, cancellationToken);
    }

    public Task LogoutAsync(RefreshRequest request, CancellationToken cancellationToken) =>
        refreshTokens.RevokeAsync(request.RefreshToken, cancellationToken);

    public async Task<UserDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);

        return UserDto.ForSelf(user);
    }

    public async Task<UserDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        await profileValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await users.GetByIdAsync(userId, cancellationToken) ?? throw new NotFoundException("User", userId);
        user.Rename(request.Name);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserDto.ForSelf(user);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await changePasswordValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await users.GetByIdAsync(userId, cancellationToken) ?? throw new NotFoundException("User", userId);
        if (user.IsDemo)
        {
            throw new ForbiddenException("Demo people have no password to change.");
        }

        // A field error (400), not a 401: the session is fine, only the typed password is wrong.
        if (!passwordHasher.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new ValidationException(
                [new FluentValidation.Results.ValidationFailure(nameof(request.CurrentPassword), "The current password is wrong.")]);
        }

        user.ChangePasswordHash(passwordHasher.Hash(request.NewPassword));
        // Other devices are logged out; this one keeps going until its access token expires, then logs in again.
        await refreshTokens.RevokeAllAsync(user.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<UserDto> UpdatePixKeyAsync(Guid userId, UpdatePixKeyRequest request, CancellationToken cancellationToken)
    {
        await pixKeyValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await users.GetByIdAsync(userId, cancellationToken) ?? throw new NotFoundException("User", userId);
        user.ChangePixKey(string.IsNullOrWhiteSpace(request.PixKey) ? null : request.PixKey);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return UserDto.ForSelf(user);
    }

    /// <summary>Looks the user up by e-mail; a malformed address simply finds nobody.</summary>
    private async Task<User?> FindAsync(string email, CancellationToken cancellationToken)
    {
        try
        {
            return await users.GetByEmailAsync(User.NormalizeEmail(email), cancellationToken);
        }
        catch (Domain.Common.DomainException)
        {
            return null;
        }
    }

    /// <summary>A new session: an access token and a refresh token.</summary>
    private async Task<AuthResponse> CreateResponseAsync(User user, CancellationToken cancellationToken)
    {
        var token = tokenService.CreateToken(user);
        var refresh = await refreshTokens.IssueAsync(user, cancellationToken);
        return new AuthResponse(UserDto.ForSelf(user), token.Token, token.ExpiresAt, refresh.Token, refresh.ExpiresAt);
    }
}
