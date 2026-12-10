using System.Security.Cryptography;
using System.Text;
using Quites.Application.Abstractions.Email;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Common.Exceptions;
using Quites.Domain.Users;

namespace Quites.Application.Auth;

/// <summary>
/// Sends 6-digit codes by e-mail and checks them. Codes are stored hashed, expire after
/// <see cref="Lifetime"/>, stop working after a few wrong guesses, and a new one is only sent once per
/// <see cref="ResendCooldown"/>, so nobody can flood an inbox.
/// </summary>
public sealed class EmailCodes(
    IOneTimeCodeRepository codes,
    IUnitOfWork unitOfWork,
    IEmailSender emailSender,
    TimeProvider timeProvider)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Replaces the user's previous code for this purpose with a new one and e-mails it. Within the
    /// cooldown of the last one, does nothing (the previous e-mail is still on its way).
    /// </summary>
    public async Task SendAsync(User user, OneTimeCodePurpose purpose, string? language, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var latest = await codes.GetLatestAsync(user.Id, purpose, cancellationToken);
        if (latest is not null && now - latest.CreatedAt < ResendCooldown)
        {
            return;
        }

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        await codes.RemoveAllAsync(user.Id, purpose, cancellationToken);
        codes.Add(OneTimeCode.Create(user.Id, purpose, Hash(code), now, Lifetime));
        await unitOfWork.SaveChangesAsync(cancellationToken);

        try
        {
            await emailSender.SendAsync(AccountEmails.WithCode(user, purpose, code, Lifetime, language), cancellationToken);
        }
        catch (EmailDeliveryException)
        {
            // Nothing reached the inbox: drop the code so asking again isn't blocked by the cooldown.
            await codes.RemoveAllAsync(user.Id, purpose, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// Checks the code. A right one is used up (all the user's codes for this purpose are removed, saved
    /// with the caller's other changes). A wrong one counts as a failed attempt and throws.
    /// </summary>
    public async Task UseAsync(User user, OneTimeCodePurpose purpose, string code, CancellationToken cancellationToken)
    {
        var latest = await codes.GetLatestAsync(user.Id, purpose, cancellationToken);
        if (latest is null || !latest.IsUsable(timeProvider.GetUtcNow()))
        {
            throw new InvalidCodeException();
        }

        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(Hash(code.Trim())), Encoding.ASCII.GetBytes(latest.CodeHash)))
        {
            latest.RegisterFailedAttempt();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new InvalidCodeException();
        }

        await codes.RemoveAllAsync(user.Id, purpose, cancellationToken);
    }

    private static string Hash(string code) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));
}
