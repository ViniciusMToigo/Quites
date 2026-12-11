using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Quites.Application.Auth;
using Quites.Application.Users;
using Quites.Web.Common.Controllers;

namespace Quites.Auth.Api.Controllers;

/// <summary>Registration with e-mail confirmation, login, password reset and the current user's profile.</summary>
[Route("api/auth")]
public sealed class AuthController(IAuthService authService, IAccountDeletionService accountDeletion) : ApiControllerBase
{
    /// <summary>The app sends its current language, so e-mails go out in it.</summary>
    private string? Language => Request.Headers.AcceptLanguage.FirstOrDefault();

    /// <summary>
    /// Creates an account and e-mails a 6-digit code to confirm the address (in the language of the
    /// Accept-Language header). No token yet: the user logs in by confirming the e-mail.
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimiting.PolicyName)]
    [ProducesResponseType<RegistrationResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<RegistrationResponse>> Register(RegisterRequest request, CancellationToken cancellationToken) =>
        Accepted(await authService.RegisterAsync(request, Language, cancellationToken));

    /// <summary>
    /// Exchanges e-mail and password for an access token. If the e-mail isn't confirmed yet, answers 403
    /// ("Email not confirmed") and sends a new code.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimiting.PolicyName)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken) =>
        Ok(await authService.LoginAsync(request, Language, cancellationToken));

    /// <summary>Confirms the e-mail with the code sent to it and logs the user in.</summary>
    [HttpPost("verify-email")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimiting.PolicyName)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> VerifyEmail(VerifyEmailRequest request, CancellationToken cancellationToken) =>
        Ok(await authService.VerifyEmailAsync(request, cancellationToken));

    /// <summary>Sends a new confirmation code. Always 204, so it says nothing about which e-mails exist.</summary>
    [HttpPost("resend-verification")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimiting.PolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ResendVerification(EmailRequest request, CancellationToken cancellationToken)
    {
        await authService.ResendVerificationAsync(request, Language, cancellationToken);
        return NoContent();
    }

    /// <summary>"Forgot my password": e-mails a reset code. Always 204, whether the e-mail has an account or not.</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimiting.PolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> ForgotPassword(EmailRequest request, CancellationToken cancellationToken)
    {
        await authService.ForgotPasswordAsync(request, Language, cancellationToken);
        return NoContent();
    }

    /// <summary>Sets a new password with the reset code and logs the user in.</summary>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimiting.PolicyName)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken) =>
        Ok(await authService.ResetPasswordAsync(request, cancellationToken));

    /// <summary>
    /// "Try the demo": creates a private copy of the demo data (Alice, Bob, Carol, three groups) and logs
    /// in as its Alice. Nothing done in it is visible to anyone else.
    /// </summary>
    [HttpPost("demo")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimiting.PolicyName)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> StartDemo(CancellationToken cancellationToken) =>
        Ok(await authService.StartDemoAsync(cancellationToken));

    /// <summary>Logging out of the demo: deletes the current user's demo copy. Does nothing for a real account.</summary>
    [HttpDelete("demo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> EndDemo(CancellationToken cancellationToken)
    {
        await authService.EndDemoAsync(CurrentUserId, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Trades a refresh token for a new session (access token and refresh token). 401 if the session ended:
    /// the token is unknown, expired, already used, or the password changed.
    /// </summary>
    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimiting.PolicyName)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshRequest request, CancellationToken cancellationToken) =>
        Ok(await authService.RefreshAsync(request, cancellationToken));

    /// <summary>Ends the session of a refresh token (logging out). Always 204.</summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken cancellationToken)
    {
        await authService.LogoutAsync(request, cancellationToken);
        return NoContent();
    }

    /// <summary>Returns the user identified by the access token.</summary>
    [HttpGet("me")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserDto>> Me(CancellationToken cancellationToken) =>
        Ok(await authService.GetProfileAsync(CurrentUserId, cancellationToken));

    /// <summary>Changes the current user's name.</summary>
    [HttpPut("me")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserDto>> UpdateMe(UpdateProfileRequest request, CancellationToken cancellationToken) =>
        Ok(await authService.UpdateProfileAsync(CurrentUserId, request, cancellationToken));

    /// <summary>
    /// Changes the password, given the current one. 400 with a "currentPassword" field error when it's
    /// wrong, 403 for demo people.
    /// </summary>
    [HttpPost("change-password")]
    [EnableRateLimiting(AuthRateLimiting.PolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        await authService.ChangePasswordAsync(CurrentUserId, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Sets or removes (null or empty) the current user's Pix key. 400 if it is not a valid key.</summary>
    [HttpPut("me/pix-key")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserDto>> UpdatePixKey(UpdatePixKeyRequest request, CancellationToken cancellationToken) =>
        Ok(await authService.UpdatePixKeyAsync(CurrentUserId, request, cancellationToken));

    /// <summary>
    /// Deletes the current user's account, given their password (400 with a "password" field error when
    /// it's wrong, 403 for demo people). Groups keep their expenses; see IAccountDeletionService.
    /// </summary>
    [HttpPost("delete-account")]
    [EnableRateLimiting(AuthRateLimiting.PolicyName)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> DeleteAccount(DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        await accountDeletion.DeleteAsync(CurrentUserId, request, cancellationToken);
        return NoContent();
    }
}
