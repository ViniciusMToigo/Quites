using Quites.Domain.Common;

namespace Quites.Domain.Users;

public sealed class User : Entity
{
    public const int MaxNameLength = 100;
    public const int MaxEmailLength = 254;

    private User()
    {
    }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Always stored trimmed and lower-case so lookups are case-insensitive.</summary>
    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    /// <summary>
    /// Whether the person proved they own the e-mail (typed the code sent to it). Accounts can only log
    /// in once it is confirmed.
    /// </summary>
    public bool EmailConfirmed { get; private set; }

    /// <summary>
    /// Set for the people of a demo copy (see "Try the demo"): each visitor gets their own users,
    /// groups and expenses, all deleted together. Null for real accounts.
    /// </summary>
    public Guid? DemoSandboxId { get; private set; }

    public bool IsDemo => DemoSandboxId is not null;

    public static User Create(string name, string email, string passwordHash) =>
        new()
        {
            Name = Guard.RequiredText(name, MaxNameLength, "name"),
            Email = NormalizeEmail(email),
            PasswordHash = Guard.RequiredText(passwordHash, int.MaxValue, "password hash"),
        };

    /// <summary>
    /// Someone added to a group by e-mail before they had an account. They have no password, so nobody
    /// can log in as them; signing up with this e-mail (and confirming it) turns this into their account,
    /// with the groups and expenses they were already in.
    /// </summary>
    public static User CreateInvited(string name, string email) =>
        new()
        {
            Name = Guard.RequiredText(name, MaxNameLength, "name"),
            Email = NormalizeEmail(email),
        };

    /// <summary>Invited and never signed up yet (see <see cref="CreateInvited"/>).</summary>
    public bool IsInvited => PasswordHash.Length == 0;

    /// <summary>A person of a demo copy. Demo users never log in with a password.</summary>
    public static User CreateDemo(string name, string email, string passwordHash, Guid sandboxId)
    {
        var user = Create(name, email, passwordHash);
        user.DemoSandboxId = Guard.RequiredId(sandboxId, "demo sandbox");
        user.EmailConfirmed = true;
        return user;
    }

    /// <summary>Replaces the password hash, e.g. after "forgot my password".</summary>
    public void ChangePasswordHash(string passwordHash) =>
        PasswordHash = Guard.RequiredText(passwordHash, int.MaxValue, "password hash");

    public void Rename(string name) =>
        Name = Guard.RequiredText(name, MaxNameLength, "name");

    public void ConfirmEmail() => EmailConfirmed = true;

    /// <summary>
    /// Trims and lower-cases the e-mail and runs a structural check (one "@", no spaces, text on both sides).
    /// Full format validation belongs to the Application layer's input validators.
    /// </summary>
    public static string NormalizeEmail(string email)
    {
        var normalized = Guard.RequiredText(email, MaxEmailLength, "email").ToLowerInvariant();

        var at = normalized.IndexOf('@', StringComparison.Ordinal);
        var isValid = at > 0
            && at == normalized.LastIndexOf('@')
            && at < normalized.Length - 1
            && !normalized.Contains(' ', StringComparison.Ordinal);

        if (!isValid)
        {
            throw new DomainException("The email is not a valid address.");
        }

        return normalized;
    }
}
