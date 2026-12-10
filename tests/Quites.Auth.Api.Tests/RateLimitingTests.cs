using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Quites.Application.Auth;

namespace Quites.Auth.Api.Tests;

[Collection(AuthApiCollection.Name)]
public class RateLimitingTests(AuthApiFactory factory)
{
    [Fact]
    public async Task Login_TooManyAttempts_Returns429WithRetryAfter()
    {
        var client = factory
            .WithWebHostBuilder(builder => builder.UseSetting("RateLimiting:Auth:PermitLimit", "3"))
            .CreateClient();
        var attempt = new LoginRequest("nobody@test.dev", "Wrong-password-1");

        for (var i = 0; i < 3; i++)
        {
            (await client.PostAsJsonAsync("/api/auth/login", attempt)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
        var blocked = await client.PostAsJsonAsync("/api/auth/login", attempt);

        blocked.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        blocked.Headers.RetryAfter.Should().NotBeNull();
        (await blocked.Content.ReadFromJsonAsync<ProblemDetails>())!.Status.Should().Be(429);
    }

    [Fact]
    public async Task OtherEndpoints_AreNotLimited()
    {
        var client = factory
            .WithWebHostBuilder(builder => builder.UseSetting("RateLimiting:Auth:PermitLimit", "1"))
            .CreateClient();

        for (var i = 0; i < 3; i++)
        {
            (await client.GetAsync("/api/health")).StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}
