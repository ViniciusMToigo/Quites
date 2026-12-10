using Quites.Domain.Common;

namespace Quites.Domain.Users;

/// <summary>What a one-time code sent by e-mail is for.</summary>
public enum OneTimeCodePurpose
{
    EmailVerification,
    PasswordReset,
}

/// <summary>
/// A short code sent to a user's e-mail. Only its hash is stored. It works until it expires or until
/// <see cref="MaxAttempts"/> wrong guesses, so a 6-digit code can't be brute-forced.
/// </summary>
public sealed class OneTimeCode : Entity
{
    public const int MaxAttempts = 5;

    private OneTimeCode()
    {
    }

    public Guid UserId { get; private set; }

    public OneTimeCodePurpose Purpose { get; private set; }

    public string CodeHash { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public int FailedAttempts { get; private set; }

    public static OneTimeCode Create(
        Guid userId, OneTimeCodePurpose purpose, string codeHash, DateTimeOffset now, TimeSpan lifetime)
    {
        if (lifetime <= TimeSpan.Zero)
        {
            throw new DomainException("A code must be valid for some time.");
        }

        return new OneTimeCode
        {
            UserId = Guard.RequiredId(userId, "user"),
            Purpose = purpose,
            CodeHash = Guard.RequiredText(codeHash, int.MaxValue, "code hash"),
            CreatedAt = now,
            ExpiresAt = now + lifetime,
        };
    }

    public bool IsUsable(DateTimeOffset now) => now < ExpiresAt && FailedAttempts < MaxAttempts;

    public void RegisterFailedAttempt() => FailedAttempts++;
}
