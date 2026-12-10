using Microsoft.Extensions.Logging;
using Quites.Application.Abstractions.Email;

namespace Quites.Infrastructure.Email;

/// <summary>
/// Used when no e-mail provider is configured (local development): writes the e-mail to the log
/// instead, so the code shows up in the API's console.
/// </summary>
public sealed class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        logger.LogWarning(
            "No e-mail provider configured (Email:BrevoApiKey). E-mail to {To}: {Subject}\n{Body}",
            message.ToEmail, message.Subject, message.TextBody);
        return Task.CompletedTask;
    }
}
