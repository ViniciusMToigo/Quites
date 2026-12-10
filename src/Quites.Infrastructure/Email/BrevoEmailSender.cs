using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Quites.Application.Abstractions.Email;
using Quites.Application.Common.Exceptions;

namespace Quites.Infrastructure.Email;

/// <summary>
/// Sends through Brevo's HTTP API. HTTPS (port 443) rather than SMTP, because free Render services
/// can't open SMTP connections.
/// </summary>
public sealed class BrevoEmailSender(HttpClient http, IOptions<EmailOptions> options, ILogger<BrevoEmailSender> logger)
    : IEmailSender
{
    public const string BaseAddress = "https://api.brevo.com/";

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var body = new
        {
            sender = new { name = settings.FromName, email = settings.FromAddress },
            to = new[] { new { email = message.ToEmail, name = message.ToName } },
            subject = message.Subject,
            htmlContent = message.HtmlBody,
            textContent = message.TextBody,
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "v3/smtp/email") { Content = JsonContent.Create(body) };
        request.Headers.Add("api-key", settings.BrevoApiKey);

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new EmailDeliveryException("Could not reach the e-mail provider.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var detail = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogError("Brevo refused the e-mail ({Status}): {Detail}", (int)response.StatusCode, detail);
                throw new EmailDeliveryException($"The e-mail provider answered {(int)response.StatusCode}.");
            }
        }
    }
}
