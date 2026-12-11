using Quites.Application.Users;

namespace Quites.Application.Auth;

public sealed record RegisterRequest(string Name, string Email, string Password);

public sealed record LoginRequest(string Email, string Password);

/// <summary>
/// AccessToken: sent to the APIs, valid until ExpiresAt (an hour). RefreshToken: traded for a new pair at
/// /api/auth/refresh until RefreshTokenExpiresAt (weeks), so the person stays logged in.
/// </summary>
public sealed record AuthResponse(
    UserDto User,
    string AccessToken,
    DateTimeOffset ExpiresAt,
    string RefreshToken = "",
    DateTimeOffset RefreshTokenExpiresAt = default);

/// <summary>The refresh token to trade (or, when logging out, to end).</summary>
public sealed record RefreshRequest(string RefreshToken);

/// <summary>The account was created (or its sign-up restarted) and a code was sent to the e-mail.</summary>
public sealed record RegistrationResponse(string Email);

public sealed record VerifyEmailRequest(string Email, string Code);

/// <summary>Asks for a new verification code, or for a password reset code.</summary>
public sealed record EmailRequest(string Email);

public sealed record ResetPasswordRequest(string Email, string Code, string NewPassword);

public sealed record UpdateProfileRequest(string Name);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

/// <summary>PixKey: normalized (see PixKeys), or null/empty to remove it.</summary>
public sealed record UpdatePixKeyRequest(string? PixKey);

/// <summary>The current password, to confirm it is really them.</summary>
public sealed record DeleteAccountRequest(string Password);
