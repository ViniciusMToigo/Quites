using Quites.Application.Users;

namespace Quites.Application.Auth;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);

    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<UserDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Creates a private copy of the demo data and logs in as its Alice.</summary>
    Task<AuthResponse> StartDemoAsync(CancellationToken cancellationToken);

    /// <summary>Deletes the current user's demo copy. Does nothing for a real account.</summary>
    Task EndDemoAsync(Guid userId, CancellationToken cancellationToken);
}
