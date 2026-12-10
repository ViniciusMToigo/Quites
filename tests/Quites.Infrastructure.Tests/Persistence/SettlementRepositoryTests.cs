using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Quites.Domain.Settlements;
using Quites.Infrastructure.Persistence.Repositories;

namespace Quites.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public class SettlementRepositoryTests(PostgresFixture fixture) : DatabaseTest(fixture)
{
    [Fact]
    public async Task Add_ThenGetByGroup_ReturnsPaymentsNewestFirstWithExactAmounts()
    {
        var users = await SaveUsersAsync("Alice", "Bob");
        var group = await SaveGroupAsync(users[0], users[1]);
        var older = Settlement.Create(group, users[1].Id, users[0].Id, 10.05m, Today.AddDays(-1));
        var newer = Settlement.Create(group, users[1].Id, users[0].Id, 20m, Today);
        await using (var db = NewContext())
        {
            var repository = new SettlementRepository(db);
            repository.Add(older);
            repository.Add(newer);
            await db.SaveChangesAsync(Ct);
        }

        await using var read = NewContext();
        var repositoryForRead = new SettlementRepository(read);
        var loaded = await repositoryForRead.GetByGroupAsync(group.Id, Ct);

        loaded.Select(s => s.Id).Should().Equal(newer.Id, older.Id);
        loaded[1].Amount.Should().Be(10.05m);
        (await repositoryForRead.AnyInGroupAsync(group.Id, Ct)).Should().BeTrue();
    }

    [Fact]
    public async Task DeletingTheGroup_DeletesItsPayments()
    {
        var users = await SaveUsersAsync("Alice", "Bob");
        var group = await SaveGroupAsync(users[0], users[1]);
        var settlement = Settlement.Create(group, users[1].Id, users[0].Id, 30m, Today);
        await using (var db = NewContext())
        {
            new SettlementRepository(db).Add(settlement);
            await db.SaveChangesAsync(Ct);
        }

        await using (var db = NewContext())
        {
            await db.Groups.Where(g => g.Id == group.Id).ExecuteDeleteAsync(Ct);
        }

        await using var read = NewContext();
        (await read.Settlements.AnyAsync(s => s.Id == settlement.Id, Ct)).Should().BeFalse();
    }
}
