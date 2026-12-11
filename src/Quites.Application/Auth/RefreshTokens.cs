using System.Security.Cryptography;
using System.Text;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Common.Exceptions;
using Quites.Domain.Users;

namespace Quites.Application.Auth;

/// <summary>A new refresh token, as given to the app (it is stored only hashed).</summary>
public sealed record IssuedRefreshToken(string Token, DateTimeOffset ExpiresAt);

/// <summary>
/// Long-lived sessions: refresh tokens that last <see cref="Lifetime"/> and are swapped for a new one on
/// each use (rotation). A reused (already swapped) token ends every session of its user.
/// </summary>
public sealed class RefreshTokens(
    IRefreshTokenRepository tokens,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    /// <summary>Opening the app at least once in this time keeps the person logged in indefinitely.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(60);

    /// <summary>Creates one for the user, saved with the caller's other changes.</summary>
    public async Task<IssuedRefreshToken> IssueAsync(User user, CancellationToken cancellationToken)
    {
        var token = NewToken();
        var refresh = RefreshToken.Create(user.Id, Hash(token), timeProvider.GetUtcNow(), Lifetime);
        tokens.Add(refresh);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new IssuedRefreshToken(token, refresh.ExpiresAt);
    }

    /// <summary>
    /// Uses a refresh token up and returns its user's id. Throws <see cref="InvalidRefreshTokenException"/>
    /// for an unknown, expired or revoked one; a reused one also ends all the user's sessions.
    /// </summary>
    public async Task<Guid> UseAsync(string token, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var stored = string.IsNullOrWhiteSpace(token)
            ? null
            : await tokens.GetByHashAsync(Hash(token), cancellationToken);

        if (stored is null)
        {
            throw new InvalidRefreshTokenException();
        }

        if (!stored.IsActive(now))
        {
            if (stored.RevokedAt is not null && now < stored.ExpiresAt)
            {
                // Swapped before, now used again: someone else has a copy. End every session.
                await tokens.RevokeAllAsync(stored.UserId, now, cancellationToken);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            throw new InvalidRefreshTokenException();
        }

        stored.Revoke(now);
        return stored.UserId;
    }

    /// <summary>Logging out: the token stops working. Unknown tokens are ignored.</summary>
    public async Task RevokeAsync(string token, CancellationToken cancellationToken)
    {
        var stored = string.IsNullOrWhiteSpace(token) ? null : await tokens.GetByHashAsync(Hash(token), cancellationToken);
        if (stored is not null)
        {
            stored.Revoke(timeProvider.GetUtcNow());
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>Ends every session of the user (after a password change, or deleting the account).</summary>
    public Task RevokeAllAsync(Guid userId, CancellationToken cancellationToken) =>
        tokens.RevokeAllAsync(userId, timeProvider.GetUtcNow(), cancellationToken);

    /// <summary>256 random bits, URL-safe.</summary>
    private static string NewToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
}
