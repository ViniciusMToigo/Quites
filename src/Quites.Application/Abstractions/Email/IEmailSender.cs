namespace Quites.Application.Abstractions.Email;

/// <summary>An e-mail to one person, with an HTML body and a plain-text one for clients without HTML.</summary>
public sealed record EmailMessage(string ToEmail, string ToName, string Subject, string HtmlBody, string TextBody);

public interface IEmailSender
{
    /// <summary>Sends the e-mail, or throws <see cref="Common.Exceptions.EmailDeliveryException"/>.</summary>
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
