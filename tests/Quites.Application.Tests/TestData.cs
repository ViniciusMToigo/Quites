using NSubstitute;
using Quites.Application.Abstractions.Persistence;
using Quites.Domain.Groups;
using Quites.Domain.Users;

namespace Quites.Application.Tests;

internal static class TestData
{
    public static readonly User Alice = Registered("Alice", "alice@example.com");
    public static readonly User Bob = Registered("Bob", "bob@example.com");
    public static readonly User Carol = Registered("Carol", "carol@example.com");
    public static readonly User Dave = Registered("Dave", "dave@example.com");

    public static readonly IReadOnlyList<User> AllUsers = [Alice, Bob, Carol, Dave];

    public static readonly DateOnly Today = new(2026, 11, 4);

    public static readonly CancellationToken Ct = CancellationToken.None;

    /// <summary>A user who signed up and confirmed their e-mail.</summary>
    private static User Registered(string name, string email)
    {
        var user = User.Create(name, email, "hash");
        user.ConfirmEmail();
        return user;
    }

    /// <summary>A fresh group (groups are mutable, so each test builds its own).</summary>
    public static Group GroupOf(User creator, params User[] others)
    {
        var group = Group.Create("Trip to Floripa", creator.Id, "BRL");
        foreach (var user in others)
        {
            group.AddMember(user.Id);
        }

        return group;
    }

    /// <summary>Makes the fake repository resolve any of the known test users by id.</summary>
    /// <summary>Users added through the fake repository are resolved too (e.g. people invited by e-mail).</summary>
    public static void ResolvesKnownUsers(this IUserRepository users)
    {
        var added = new List<User>();
        users.When(u => u.Add(Arg.Any<User>())).Do(call => added.Add(call.Arg<User>()));

        users.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => AllUsers.FirstOrDefault(u => u.Id == call.ArgAt<Guid>(0)));
        users.GetByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var ids = call.ArgAt<IEnumerable<Guid>>(0).ToHashSet();
                return (IReadOnlyList<User>)AllUsers.Concat(added).Where(u => ids.Contains(u.Id)).ToList();
            });
    }
}
