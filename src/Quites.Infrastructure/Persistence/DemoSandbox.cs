using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Quites.Application.Abstractions.Demo;
using Quites.Application.Abstractions.Security;
using Quites.Domain.Expenses;
using Quites.Domain.Groups;
using Quites.Domain.Settlements;
using Quites.Domain.Users;

namespace Quites.Infrastructure.Persistence;

/// <summary>Names used by every demo copy.</summary>
public static class DemoData
{
    public const string EmailDomain = "demo.quites.dev";
    public const string TripGroupName = "Trip to Floripa";
    public const string ApartmentGroupName = "Apartment 42";
    public const string SummerGroupName = "Summer house";

    /// <summary>Expenses of <see cref="SummerGroupName"/>: a long list, to see the app with plenty of data.</summary>
    public static readonly (string Description, decimal Amount)[] SummerExpenses =
    [
        ("House rental (deposit)", 1500.00m), ("Supermarket", 412.35m), ("Barbecue meat", 286.90m),
        ("Beer and ice", 154.00m), ("Gas for the trip", 320.00m), ("Tolls", 87.60m), ("Pharmacy", 46.20m),
        ("Bakery", 38.50m), ("Fish market", 198.00m), ("Pizza night", 167.80m), ("Beach chairs", 120.00m),
        ("Sunscreen", 79.90m), ("Ice cream", 42.00m), ("Kayak rental", 240.00m), ("Fruit stand", 55.40m),
        ("Charcoal", 36.00m), ("Wine", 189.00m), ("Cleaning lady", 250.00m), ("Gas refill", 130.00m),
        ("Board games", 98.70m), ("Snacks for the road", 64.30m), ("Lunch at the pier", 312.50m),
        ("Parking", 40.00m), ("Açaí", 57.00m), ("Fishing gear", 145.00m), ("Firewood", 60.00m),
        ("Breakfast supplies", 118.25m), ("Dinner out", 426.00m), ("Bike rental", 180.00m),
        ("House rental (balance)", 1500.00m),
    ];
}

/// <summary>
/// Creates and deletes private demo copies. Entities are created through the domain factories
/// (not raw SQL), so demo data obeys the same business rules as real data.
/// </summary>
public sealed class DemoSandbox(
    QuitesDbContext db, IPasswordHasher passwordHasher, TimeProvider timeProvider, DemoAssets assets)
    : IDemoSandbox
{
    public async Task<User> CreateAsync(CancellationToken cancellationToken)
    {
        var sandboxId = Guid.NewGuid();
        var suffix = sandboxId.ToString("N")[..8];

        // Demo users never log in with a password: they get a random one nobody knows (hashed once,
        // PBKDF2 is slow on purpose).
        var passwordHash = passwordHasher.Hash(RandomSecret());
        User Person(string name) =>
            User.CreateDemo(name, $"{name.ToLowerInvariant()}.{suffix}@{DemoData.EmailDomain}", passwordHash, sandboxId);

        var alice = Person("Alice");
        var bob = Person("Bob");
        var carol = Person("Carol");

        // Made-up random keys, so the demo shows "Pay with Pix" where Alice owes Bob or Carol.
        bob.ChangePixKey(Guid.NewGuid().ToString());
        carol.ChangePixKey(Guid.NewGuid().ToString());
        db.Users.AddRange(alice, bob, carol);
        var pictures = await assets.EnsureUploadedAsync(cancellationToken);
        AddDemoGroups(alice, bob, carol, pictures);

        await db.SaveChangesAsync(cancellationToken);
        return alice;
    }

    public async Task DeleteAsync(Guid sandboxId, CancellationToken cancellationToken)
    {
        var userIds = await db.Users
            .Where(u => u.DemoSandboxId == sandboxId)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        // Demo people only belong to groups of their own copy (see GroupService.AddMemberAsync), so
        // deleting the groups they manage takes every expense, share, payment and membership with it.
        await db.Groups.Where(g => userIds.Contains(g.OwnerUserId)).ExecuteDeleteAsync(cancellationToken);
        await db.Users.Where(u => u.DemoSandboxId == sandboxId).ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>Deletes the copies of visitors who left without logging out.</summary>
    public async Task<int> DeleteOlderThanAsync(TimeSpan age, CancellationToken cancellationToken)
    {
        var cutoff = timeProvider.GetUtcNow() - age;
        var sandboxIds = await db.Users
            .Where(u => u.DemoSandboxId != null
                && EF.Property<DateTimeOffset>(u, QuitesDbContext.CreatedAtColumn) < cutoff)
            .Select(u => u.DemoSandboxId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var sandboxId in sandboxIds)
        {
            await DeleteAsync(sandboxId, cancellationToken);
        }

        return sandboxIds.Count;
    }

    private static string RandomSecret() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private void AddDemoGroups(User alice, User bob, User carol, bool pictures)
    {
        var trip = Group.Create(DemoData.TripGroupName, alice.Id, "BRL");
        trip.AddMember(bob.Id);
        trip.AddMember(carol.Id);

        var apartment = Group.Create(DemoData.ApartmentGroupName, bob.Id, "BRL");
        apartment.AddMember(alice.Id);

        var summer = Group.Create(DemoData.SummerGroupName, alice.Id, "BRL");
        summer.AddMember(bob.Id);
        summer.AddMember(carol.Id);

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var airbnb = Expense.Create(trip, "Airbnb (3 nights)", 1200.00m, today.AddDays(-10), alice.Id);
        var dinner = Expense.Create(trip, "Dinner at the beach", 345.60m, today.AddDays(-9), bob.Id);
        var groceries = Expense.Create(trip, "Groceries", 213.37m, today.AddDays(-7), alice.Id);

        // Shared pictures (see DemoAssets): faces, covers and a few receipts, so the demo isn't bare.
        if (pictures)
        {
            alice.ChangePhoto(DemoAssets.KeyOf("alice"));
            bob.ChangePhoto(DemoAssets.KeyOf("bob"));
            carol.ChangePhoto(DemoAssets.KeyOf("carol"));
            trip.ChangePhoto(DemoAssets.KeyOf("trip"));
            apartment.ChangePhoto(DemoAssets.KeyOf("apartment"));
            summer.ChangePhoto(DemoAssets.KeyOf("summer"));
            airbnb.AttachReceipt(DemoAssets.KeyOf("receipt-airbnb"), "image/jpeg");
            dinner.AttachReceipt(DemoAssets.KeyOf("receipt-dinner"), "image/jpeg");
            groceries.AttachReceipt(DemoAssets.KeyOf("receipt-groceries"), "image/jpeg");
        }

        db.Groups.AddRange(trip, apartment, summer);
        AddSummerExpenses(summer, today, alice, bob, carol);
        db.Expenses.AddRange(
            airbnb,
            dinner,
            Expense.Create(trip, "Car rental", 480.00m, today.AddDays(-8), carol.Id),
            groceries,
            // Custom splits: only some of the group, and a split by percentage.
            Expense.Create(trip, "Boat tour", 300.00m, today.AddDays(-6), bob.Id,
                ExpenseSplit.EqualAmong([alice.Id, bob.Id])),
            // Bob paid the rent, so here Alice owes him and the demo shows "Pay with Pix".
            Expense.Create(apartment, "Rent", 1500.00m, today.AddDays(-4), bob.Id),
            Expense.Create(apartment, "Internet bill", 120.00m, today.AddDays(-3), bob.Id),
            Expense.Create(apartment, "Electricity bill", 250.00m, today.AddDays(-2), alice.Id,
                new ExpenseSplit(SplitMethod.Percentage, [new SplitPart(alice.Id, 40m), new SplitPart(bob.Id, 60m)])),
            Expense.Create(apartment, "Cleaning supplies", 57.90m, today.AddDays(-1), alice.Id));

        // A payment already made, so the demo shows partially settled balances.
        db.Settlements.Add(Settlement.Create(trip, carol.Id, alice.Id, 100.00m, today.AddDays(-2)));
    }

    /// <summary>
    /// A long list of expenses over two months, with payers taking turns and a few custom splits, so the
    /// demo shows how the app looks with lots of data.
    /// </summary>
    private void AddSummerExpenses(Group summer, DateOnly today, User alice, User bob, User carol)
    {
        User[] payers = [alice, bob, carol];
        for (var i = 0; i < DemoData.SummerExpenses.Length; i++)
        {
            var (description, amount) = DemoData.SummerExpenses[i];
            var date = today.AddDays(-60 + i * 2);
            var payer = payers[i % payers.Length];
            ExpenseSplit? split = (i % 7) switch
            {
                // Now and then only two of them take part, or a couple counts double.
                3 => ExpenseSplit.EqualAmong([alice.Id, bob.Id]),
                5 => new ExpenseSplit(SplitMethod.Shares,
                    [new SplitPart(alice.Id, 1m), new SplitPart(bob.Id, 1m), new SplitPart(carol.Id, 2m)]),
                _ => null,
            };
            db.Expenses.Add(Expense.Create(summer, description, amount, date, payer.Id, split));
        }
    }
}
