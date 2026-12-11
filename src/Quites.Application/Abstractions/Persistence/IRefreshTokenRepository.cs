using Quites.Domain.Users;

namespace Quites.Application.Abstractions.Persistence;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken);

    void Add(RefreshToken token);

    /// <summary>Ends every session of the user (marks their active tokens revoked, saved with the caller's changes).</summary>
    Task RevokeAllAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);
}
