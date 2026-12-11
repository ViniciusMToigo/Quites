using Quites.Domain.Common;

namespace Quites.Domain.Users;

/// <summary>
/// Keeps a user logged in on one device for weeks: the app trades it for a new short-lived access token
/// (and a new refresh token) when the old one expires. Only its hash is stored. Each one works once: using
/// it replaces it, and using a replaced one again means it was stolen, so every session of the user ends.
/// </summary>
public sealed class RefreshToken : Entity
{
    private RefreshToken()
    {
    }

    public Guid UserId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>When it was used (replaced) or revoked (logout, password change); null while it works.</summary>
    public DateTimeOffset? RevokedAt { get; private set; }

    public static RefreshToken Create(Guid userId, string tokenHash, DateTimeOffset now, TimeSpan lifetime)
    {
        if (lifetime <= TimeSpan.Zero)
        {
            throw new DomainException("A refresh token must be valid for some time.");
        }

        return new RefreshToken
        {
            UserId = Guard.RequiredId(userId, "user"),
            TokenHash = Guard.RequiredText(tokenHash, int.MaxValue, "token hash"),
            CreatedAt = now,
            ExpiresAt = now + lifetime,
        };
    }

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && now < ExpiresAt;

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
