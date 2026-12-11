using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Quites.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Quites.Api.Tests;

/// <summary>How the API behaves when hosted outside Development (the Render deploy).</summary>
[Collection(QuitesApiCollection.Name)]
public class HostingTests(QuitesApiFactory factory)
{
    [Fact]
    public async Task Health_IsPublic_Returns200()
    {
        var response = await factory.CreateClient().GetAsync("/api/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("https://localhost")] // the Android app built for Google Play
    [InlineData("http://localhost")] // the Android app in development
    [InlineData("https://quites-web.onrender.com")]
    public async Task Cors_AllowsTheAppsOwnOrigins(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/groups");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await factory.CreateClient().SendAsync(request);

        response.Headers.GetValues("Access-Control-Allow-Origin").Should().ContainSingle(origin);
    }

    [Fact]
    public async Task Production_WithMigrateOnStartup_MigratesTheDatabase()
    {
        await using var database = new PostgreSqlBuilder().WithImage("postgres:16-alpine").Build();
        await database.StartAsync();
        await using var api = ProductionApi(database, migrateOnStartup: true);

        var response = await api.CreateClient().GetAsync("/api/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuitesDbContext>();
        (await db.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task Production_ByDefault_LeavesTheDatabaseAlone()
    {
        await using var database = new PostgreSqlBuilder().WithImage("postgres:16-alpine").Build();
        await database.StartAsync();
        await using var api = ProductionApi(database, migrateOnStartup: null);

        await api.CreateClient().GetAsync("/api/health");

        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<QuitesDbContext>();
        (await db.Database.GetAppliedMigrationsAsync()).Should().BeEmpty();
    }

    private static WebApplicationFactory<Program> ProductionApi(PostgreSqlContainer database, bool? migrateOnStartup) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:Quites", database.GetConnectionString());
            builder.UseSetting("Jwt:SigningKey", "test-signing-key-that-is-long-enough-0123456789");
            if (migrateOnStartup is not null)
            {
                builder.UseSetting("Database:MigrateOnStartup", migrateOnStartup.Value.ToString());
            }
        });
}
