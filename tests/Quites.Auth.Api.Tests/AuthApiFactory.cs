using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Quites.Application.Abstractions.Email;
using Quites.Infrastructure;
using Testcontainers.PostgreSql;

namespace Quites.Auth.Api.Tests;

/// <summary>
/// Hosts the real Auth API in memory against a throw-away PostgreSQL container (Docker required).
/// The Expenses API owns the schema, so here the tests apply the migrations themselves.
/// </summary>
public sealed class AuthApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    /// <summary>Every e-mail the API "sent", so tests can read the codes in them.</summary>
    public FakeEmailSender Emails { get; } = new();

    public async Task InitializeAsync()
    {
        await _database.StartAsync();
        await Services.InitializeDatabaseAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Quites", _database.GetConnectionString());
        // Tests share one client IP; the limit itself is tested in RateLimitingTests.
        builder.UseSetting("RateLimiting:Auth:PermitLimit", "1000");
        builder.ConfigureTestServices(services => services.AddSingleton<IEmailSender>(Emails));
    }
}

[CollectionDefinition(Name)]
public sealed class AuthApiCollection : ICollectionFixture<AuthApiFactory>
{
    public const string Name = "Auth API";
}

public sealed class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sent = new();

    public IReadOnlyList<EmailMessage> SentTo(string email) =>
        _sent.Where(m => m.ToEmail == email).ToList();

    /// <summary>The 6-digit code of the last e-mail sent to this address.</summary>
    public string LastCodeFor(string email) =>
        Regex.Match(SentTo(email)[^1].TextBody, @"\b\d{6}\b").Value;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        _sent.Enqueue(message);
        return Task.CompletedTask;
    }
}
