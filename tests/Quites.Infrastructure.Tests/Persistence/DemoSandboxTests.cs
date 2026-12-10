using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Quites.Domain.Users;
using Quites.Infrastructure.Persistence;
using Quites.Infrastructure.Security;

namespace Quites.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public class DemoSandboxTests(PostgresFixture fixture) : DatabaseTest(fixture)
{
    private readonly PasswordHasher _hasher = new();

    private async Task<User> CreateCopyAsync()
    {
        await using var db = NewContext();
        return await new DemoSandbox(db, _hasher, TimeProvider.System).CreateAsync(Ct);
    }

    private async Task<int> CountUsersAsync(Guid sandboxId)
    {
        await using var db = NewContext();
        return await db.Users.CountAsync(u => u.DemoSandboxId == sandboxId, Ct);
    }

    [Fact]
    public async Task CreateAsync_GivesEachVisitorTheirOwnPeopleGroupsExpensesAndPayment()
    {
        var alice = await CreateCopyAsync();

        alice.Name.Should().Be("Alice");
        alice.IsDemo.Should().BeTrue();
        alice.Email.Should().EndWith("@" + DemoData.EmailDomain);

        await using var db = NewContext();
        var people = await db.Users.Where(u => u.DemoSandboxId == alice.DemoSandboxId).ToListAsync(Ct);
        people.Select(u => u.Name).Should().BeEquivalentTo(["Alice", "Bob", "Carol"]);
        var ids = people.Select(u => u.Id).ToList();
        var trip = await db.Groups.Include(g => g.Members)
            .SingleAsync(g => g.Name == DemoData.TripGroupName && ids.Contains(g.OwnerUserId), Ct);
        trip.Members.Should().HaveCount(3);
        trip.Currency.Should().Be("BRL");
        (await db.Expenses.CountAsync(e => e.GroupId == trip.Id, Ct)).Should().Be(5);
        (await db.Settlements.CountAsync(s => s.GroupId == trip.Id, Ct)).Should().Be(1);

        var summer = await db.Groups.SingleAsync(g => g.Name == DemoData.SummerGroupName && ids.Contains(g.OwnerUserId), Ct);
        (await db.Expenses.CountAsync(e => e.GroupId == summer.Id, Ct)).Should().Be(DemoData.SummerExpenses.Length);
    }

    [Fact]
    public async Task CreateAsync_TwiceGivesTwoSeparateCopies()
    {
        var first = await CreateCopyAsync();
        var second = await CreateCopyAsync();

        second.DemoSandboxId!.Value.Should().NotBe(first.DemoSandboxId!.Value);
        second.Email.Should().NotBe(first.Email);
    }

    [Fact]
    public async Task DeleteAsync_RemovesOnlyThatCopyWithAllItsData()
    {
        var kept = await CreateCopyAsync();
        var deleted = await CreateCopyAsync();

        await using (var db = NewContext())
        {
            await new DemoSandbox(db, _hasher, TimeProvider.System).DeleteAsync(deleted.DemoSandboxId!.Value, Ct);
        }

        (await CountUsersAsync(deleted.DemoSandboxId!.Value)).Should().Be(0);
        (await CountUsersAsync(kept.DemoSandboxId!.Value)).Should().Be(3);
        await using var check = NewContext();
        (await check.Groups.AnyAsync(g => g.OwnerUserId == deleted.Id, Ct)).Should().BeFalse();
        (await check.Groups.AnyAsync(g => g.OwnerUserId == kept.Id, Ct)).Should().BeTrue();
    }

    [Fact]
    public async Task DeleteOlderThanAsync_RemovesAbandonedCopiesOnly()
    {
        var old = await CreateCopyAsync();
        var recent = await CreateCopyAsync();
        await using (var db = NewContext())
        {
            // Pretend the first visitor left seven hours ago without logging out.
            await db.Users.Where(u => u.DemoSandboxId == old.DemoSandboxId).ExecuteUpdateAsync(
                set => set.SetProperty(
                    u => EF.Property<DateTimeOffset>(u, QuitesDbContext.CreatedAtColumn),
                    DateTimeOffset.UtcNow.AddHours(-7)),
                Ct);
        }

        await using (var db = NewContext())
        {
            await new DemoSandbox(db, _hasher, TimeProvider.System).DeleteOlderThanAsync(TimeSpan.FromHours(6), Ct);
        }

        (await CountUsersAsync(old.DemoSandboxId!.Value)).Should().Be(0);
        (await CountUsersAsync(recent.DemoSandboxId!.Value)).Should().Be(3);
    }
}
