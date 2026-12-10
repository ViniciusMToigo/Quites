using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Racha.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Racha.Api.Tests;

/// <summary>How the API behaves when hosted outside Development (the Render deploy).</summary>
[Collection(RachaApiCollection.Name)]
public class HostingTests(RachaApiFactory factory)
{
    [Fact]
    public async Task Health_IsPublic_Returns200()
    {
        var response = await factory.CreateClient().GetAsync("/api/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Production_WithMigrateOnStartup_MigratesAndSeedsTheDatabase()
    {
        await using var database = new PostgreSqlBuilder().WithImage("postgres:16-alpine").Build();
        await database.StartAsync();
        await using var api = ProductionApi(database, migrateOnStartup: true);

        var response = await api.CreateClient().GetAsync("/api/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RachaDbContext>();
        (await db.Database.GetPendingMigrationsAsync()).Should().BeEmpty();
        (await db.Users.AnyAsync(u => u.Email == DemoData.AliceEmail)).Should().BeTrue();
    }

    [Fact]
    public async Task Production_ByDefault_LeavesTheDatabaseAlone()
    {
        await using var database = new PostgreSqlBuilder().WithImage("postgres:16-alpine").Build();
        await database.StartAsync();
        await using var api = ProductionApi(database, migrateOnStartup: null);

        await api.CreateClient().GetAsync("/api/health");

        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<RachaDbContext>();
        (await db.Database.GetAppliedMigrationsAsync()).Should().BeEmpty();
    }

    private static WebApplicationFactory<Program> ProductionApi(PostgreSqlContainer database, bool? migrateOnStartup) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:Racha", database.GetConnectionString());
            builder.UseSetting("Jwt:SigningKey", "test-signing-key-that-is-long-enough-0123456789");
            if (migrateOnStartup is not null)
            {
                builder.UseSetting("Database:MigrateOnStartup", migrateOnStartup.Value.ToString());
                builder.UseSetting("Database:SeedDemoData", "true");
            }
        });
}
