using Quites.Application.Users;

namespace Quites.Application.Auth;

public sealed record RegisterRequest(string Name, string Email, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record AuthResponse(UserDto User, string AccessToken, DateTimeOffset ExpiresAt);

/// <summary>The account was created (or its sign-up restarted) and a code was sent to the e-mail.</summary>
public sealed record RegistrationResponse(string Email);

public sealed record VerifyEmailRequest(string Email, string Code);

/// <summary>Asks for a new verification code, or for a password reset code.</summary>
public sealed record EmailRequest(string Email);

public sealed record ResetPasswordRequest(string Email, string Code, string NewPassword);

public sealed record UpdateProfileRequest(string Name);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
