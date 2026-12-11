using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Quites.Application.Abstractions.Storage;
using Quites.Domain.Users;
using Quites.Infrastructure.Persistence;
using Quites.Infrastructure.Security;

namespace Quites.Infrastructure.Tests.Persistence;

[Collection(PostgresCollection.Name)]
public class DemoSandboxTests(PostgresFixture fixture) : DatabaseTest(fixture)
{
    private readonly PasswordHasher _hasher = new();
    private readonly MemoryStorage _storage = new();

    private DemoSandbox Sandbox(QuitesDbContext db) =>
        new(db, _hasher, TimeProvider.System, new DemoAssets(_storage, NullLogger<DemoAssets>.Instance));

    private async Task<User> CreateCopyAsync()
    {
        await using var db = NewContext();
        return await Sandbox(db).CreateAsync(Ct);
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
            await Sandbox(db).DeleteAsync(deleted.DemoSandboxId!.Value, Ct);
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
            await Sandbox(db).DeleteOlderThanAsync(TimeSpan.FromHours(6), Ct);
        }

        (await CountUsersAsync(old.DemoSandboxId!.Value)).Should().Be(0);
        (await CountUsersAsync(recent.DemoSandboxId!.Value)).Should().Be(3);
    }

    [Fact]
    public async Task CreateAsync_UploadsTheDemoPicturesOnceAndSharesThem()
    {
        var first = await CreateCopyAsync();
        var second = await CreateCopyAsync();

        _storage.Files.Keys.Should().BeEquivalentTo(DemoAssets.Names.Select(DemoAssets.KeyOf));
        _storage.Saves.Should().Be(DemoAssets.Names.Length, "the second copy reuses the same files");
        first.PhotoKey.Should().Be(DemoAssets.KeyOf("alice"));
        second.PhotoKey.Should().Be(DemoAssets.KeyOf("alice"));

        await using var db = NewContext();
        var trip = await db.Groups.SingleAsync(g => g.OwnerUserId == first.Id && g.Name == DemoData.TripGroupName, Ct);
        trip.PhotoKey.Should().Be(DemoAssets.KeyOf("trip"));
        (await db.Expenses.CountAsync(e => e.GroupId == trip.Id && e.ReceiptKey != null, Ct)).Should().Be(3);
    }

    /// <summary>Keeps files in memory.</summary>
    private sealed class MemoryStorage : IFileStorage
    {
        public Dictionary<string, byte[]> Files { get; } = [];

        public int Saves { get; private set; }

        public bool IsAvailable => true;

        public async Task SaveAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
        {
            using var copy = new MemoryStream();
            await content.CopyToAsync(copy, cancellationToken);
            Files[key] = copy.ToArray();
            Saves++;
        }

        public Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken) =>
            Task.FromResult<Stream?>(Files.TryGetValue(key, out var bytes) ? new MemoryStream(bytes) : null);

        public Task DeleteAsync(string key, CancellationToken cancellationToken)
        {
            Files.Remove(key);
            return Task.CompletedTask;
        }
    }
}
