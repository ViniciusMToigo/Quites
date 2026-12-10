using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Quites.Application.Abstractions.Email;
using Quites.Application.Common.Exceptions;
using Quites.Infrastructure.Email;

namespace Quites.Infrastructure.Tests.Email;

public class BrevoEmailSenderTests
{
    private static readonly EmailMessage Message = new("alice@example.com", "Alice", "Your code", "<b>123456</b>", "123456");

    private sealed class StubHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent("{}") };
        }
    }

    private static (BrevoEmailSender Sender, StubHandler Handler) Create(HttpStatusCode status)
    {
        var handler = new StubHandler(status);
        var http = new HttpClient(handler) { BaseAddress = new Uri(BrevoEmailSender.BaseAddress) };
        var options = Options.Create(new EmailOptions { FromAddress = "quites@example.com", FromName = "Quites", BrevoApiKey = "key-123" });
        return (new BrevoEmailSender(http, options, NullLogger<BrevoEmailSender>.Instance), handler);
    }

    [Fact]
    public async Task SendAsync_PostsTheEmailToBrevosApiWithTheKey()
    {
        var (sender, handler) = Create(HttpStatusCode.Created);

        await sender.SendAsync(Message, CancellationToken.None);

        handler.Request!.Method.Should().Be(HttpMethod.Post);
        handler.Request.RequestUri!.ToString().Should().Be("https://api.brevo.com/v3/smtp/email");
        handler.Request.Headers.GetValues("api-key").Should().Equal("key-123");
        var body = JsonDocument.Parse(handler.Body!).RootElement;
        body.GetProperty("sender").GetProperty("email").GetString().Should().Be("quites@example.com");
        body.GetProperty("to")[0].GetProperty("email").GetString().Should().Be("alice@example.com");
        body.GetProperty("subject").GetString().Should().Be("Your code");
        body.GetProperty("htmlContent").GetString().Should().Be("<b>123456</b>");
        body.GetProperty("textContent").GetString().Should().Be("123456");
    }

    [Fact]
    public async Task SendAsync_WhenBrevoRefuses_ThrowsEmailDeliveryException()
    {
        var (sender, _) = Create(HttpStatusCode.Unauthorized);

        var act = () => sender.SendAsync(Message, CancellationToken.None);

        await act.Should().ThrowAsync<EmailDeliveryException>();
    }
}
