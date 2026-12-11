using Quites.Application.Users;

namespace Quites.Application.Auth;

public interface IAuthService
{
    /// <summary>
    /// Creates an account and e-mails a code to confirm the address. No token yet: the user logs in by
    /// confirming (<see cref="VerifyEmailAsync"/>). <paramref name="language"/> picks the e-mail's language.
    /// </summary>
    Task<RegistrationResponse> RegisterAsync(RegisterRequest request, string? language, CancellationToken cancellationToken);

    /// <summary>
    /// Logs in. With the right password but an unconfirmed e-mail, sends a new code and throws
    /// <see cref="Common.Exceptions.EmailNotConfirmedException"/>.
    /// </summary>
    Task<AuthResponse> LoginAsync(LoginRequest request, string? language, CancellationToken cancellationToken);

    /// <summary>Confirms the e-mail with the code sent to it, and logs the user in.</summary>
    Task<AuthResponse> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken cancellationToken);

    /// <summary>Sends a new confirmation code. Silent for unknown or already confirmed e-mails.</summary>
    Task ResendVerificationAsync(EmailRequest request, string? language, CancellationToken cancellationToken);

    /// <summary>"Forgot my password": e-mails a reset code. Silent for unknown e-mails.</summary>
    Task ForgotPasswordAsync(EmailRequest request, string? language, CancellationToken cancellationToken);

    /// <summary>Sets a new password with the reset code, and logs the user in.</summary>
    Task<AuthResponse> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);

    Task<UserDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Changes the current user's name.</summary>
    Task<UserDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Changes the password, knowing the current one (400 with a "currentPassword" error if it's wrong).
    /// Demo people have no password to change.
    /// </summary>
    Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken);

    /// <summary>Sets or removes (null or empty) the user's Pix key. 400 if it is not a valid key.</summary>
    Task<UserDto> UpdatePixKeyAsync(Guid userId, UpdatePixKeyRequest request, CancellationToken cancellationToken);

    /// <summary>Creates a private copy of the demo data and logs in as its Alice.</summary>
    Task<AuthResponse> StartDemoAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Trades a refresh token for a new access token and a new refresh token (the old one stops working).
    /// 401 if it is unknown, expired or already used; reusing one ends all the user's sessions.
    /// </summary>
    Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken);

    /// <summary>Ends the session of this refresh token. Unknown tokens are ignored.</summary>
    Task LogoutAsync(RefreshRequest request, CancellationToken cancellationToken);

    /// <summary>Deletes the current user's demo copy. Does nothing for a real account.</summary>
    Task EndDemoAsync(Guid userId, CancellationToken cancellationToken);
}
