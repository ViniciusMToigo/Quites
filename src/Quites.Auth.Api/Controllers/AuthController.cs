using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Quites.Application.Auth;
using Quites.Application.Users;
using Quites.Web.Common.Controllers;

namespace Quites.Auth.Api.Controllers;

/// <summary>User registration, login and the current user's profile.</summary>
[Route("api/auth")]
public sealed class AuthController(IAuthService authService) : ApiControllerBase
{
    /// <summary>Creates an account and returns an access token, so the user is logged in right away.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimiting.PolicyName)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.RegisterAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Me), response);
    }

    /// <summary>Exchanges e-mail and password for an access token.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(AuthRateLimiting.PolicyName)]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken cancellationToken) =>
        Ok(await authService.LoginAsync(request, cancellationToken));

    /// <summary>
    /// "Try the demo": creates a private copy of the demo data (Alice, Bob, Carol, two groups) and logs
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

    /// <summary>Returns the user identified by the access token.</summary>
    [HttpGet("me")]
    [ProducesResponseType<UserDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<UserDto>> Me(CancellationToken cancellationToken) =>
        Ok(await authService.GetProfileAsync(CurrentUserId, cancellationToken));
}
