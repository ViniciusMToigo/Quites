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

    /// <summary>The fixed demo accounts of earlier versions, whose password was public.</summary>
    public static readonly string[] LegacyEmails = ["alice@racha.dev", "bob@racha.dev", "carol@racha.dev"];
}

/// <summary>
/// Creates and deletes private demo copies. Entities are created through the domain factories
/// (not raw SQL), so demo data obeys the same business rules as real data.
/// </summary>
public sealed class DemoSandbox(QuitesDbContext db, IPasswordHasher passwordHasher, TimeProvider timeProvider)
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
        db.Users.AddRange(alice, bob, carol);
        AddDemoGroups(alice, bob, carol);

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
        // deleting the groups they created takes every expense, share, payment and membership with it.
        await db.Groups.Where(g => userIds.Contains(g.CreatedByUserId)).ExecuteDeleteAsync(cancellationToken);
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

    /// <summary>
    /// Earlier versions had fixed demo accounts with the password on the login page. Their password is
    /// replaced by a random one, so nobody can log in with it any more. Their data is left untouched.
    /// </summary>
    public async Task LockLegacyDemoAccountsAsync(CancellationToken cancellationToken)
    {
        var legacy = await db.Users
            .Where(u => DemoData.LegacyEmails.Contains(u.Email))
            .ToListAsync(cancellationToken);
        if (legacy.Count == 0 || !passwordHasher.Verify("Demo123!", legacy[0].PasswordHash))
        {
            return;
        }

        var lockedHash = passwordHasher.Hash(RandomSecret());
        legacy.ForEach(user => user.ChangePasswordHash(lockedHash));
        await db.SaveChangesAsync(cancellationToken);
    }

    private static string RandomSecret() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private void AddDemoGroups(User alice, User bob, User carol)
    {
        var trip = Group.Create(DemoData.TripGroupName, alice.Id, "BRL");
        trip.AddMember(bob.Id);
        trip.AddMember(carol.Id);

        var apartment = Group.Create(DemoData.ApartmentGroupName, bob.Id, "BRL");
        apartment.AddMember(alice.Id);

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

        db.Groups.AddRange(trip, apartment);
        db.Expenses.AddRange(
            Expense.Create(trip, "Airbnb (3 nights)", 1200.00m, today.AddDays(-10), alice.Id),
            Expense.Create(trip, "Dinner at the beach", 345.60m, today.AddDays(-9), bob.Id),
            Expense.Create(trip, "Car rental", 480.00m, today.AddDays(-8), carol.Id),
            Expense.Create(trip, "Groceries", 213.37m, today.AddDays(-7), alice.Id),
            Expense.Create(apartment, "Internet bill", 120.00m, today.AddDays(-3), bob.Id),
            Expense.Create(apartment, "Cleaning supplies", 57.90m, today.AddDays(-1), alice.Id));

        // A payment already made, so the demo shows partially settled balances.
        db.Settlements.Add(Settlement.Create(trip, carol.Id, alice.Id, 100.00m, today.AddDays(-2)));
    }
}
