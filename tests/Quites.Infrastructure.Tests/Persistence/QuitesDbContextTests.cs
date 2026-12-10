using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Quites.Infrastructure.Persistence;

namespace Quites.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public class QuitesDbContextTests(PostgresFixture fixture) : DatabaseTest(fixture)
{
    [Fact]
    public async Task SaveChanges_StampsCreatedAtOnNewEntities()
    {
        var before = DateTimeOffset.UtcNow.AddSeconds(-5);

        var users = await SaveUsersAsync("Alice");

        await using var db = NewContext();
        var createdAt = await db.Users
            .Where(u => u.Id == users[0].Id)
            .Select(u => EF.Property<DateTimeOffset>(u, QuitesDbContext.CreatedAtColumn))
            .SingleAsync(Ct);

        createdAt.Should().BeAfter(before).And.BeBefore(DateTimeOffset.UtcNow.AddSeconds(5));
    }
}
