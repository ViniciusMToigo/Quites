namespace Quites.Infrastructure.Email;

/// <summary>
/// "Email" settings. Without a Brevo API key (local development, tests), e-mails are only written to
/// the log, so the code can be read from the API's console.
/// </summary>
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    /// <summary>The sender address. Brevo replaces free addresses (Gmail…) with one of its own domains.</summary>
    public string FromAddress { get; set; } = "no-reply@quites.dev";

    public string FromName { get; set; } = "Quites";

    /// <summary>API key of Brevo's transactional e-mail API (a secret: environment variable only).</summary>
    public string? BrevoApiKey { get; set; }
}
