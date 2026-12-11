using FluentAssertions;
using FluentValidation;
using NSubstitute;
using Quites.Application.Abstractions.Persistence;
using Microsoft.Extensions.Logging.Abstractions;
using Quites.Application.Abstractions.Security;
using Quites.Application.Abstractions.Storage;
using Quites.Application.Auth;
using Quites.Application.Common.Exceptions;
using Quites.Domain.Expenses;
using Quites.Domain.Groups;
using Quites.Domain.Settlements;
using Quites.Domain.Users;
using static Quites.Application.Tests.TestData;

namespace Quites.Application.Tests.Auth;

public class AccountDeletionServiceTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IGroupRepository _groups = Substitute.For<IGroupRepository>();
    private readonly IExpenseRepository _expenses = Substitute.For<IExpenseRepository>();
    private readonly ISettlementRepository _settlements = Substitute.For<ISettlementRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly IFileStorage _receipts = Substitute.For<IFileStorage>();
    private readonly List<User> _people = [];
    private readonly AccountDeletionService _sut;

    // Fresh people per test: deleting changes them.
    private readonly User _alice;
    private readonly User _bob;
    private readonly User _carol;

    public AccountDeletionServiceTests()
    {
        _alice = Person("Alice", "alice@example.com");
        _bob = Person("Bob", "bob@example.com");
        _carol = Person("Carol", "carol@example.com");

        _hasher.Verify(Arg.Any<string>(), Arg.Any<string>())
            .Returns(call => call.ArgAt<string>(1) == $"hashed:{call.ArgAt<string>(0)}");
        _users.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(call => _people.FirstOrDefault(u => u.Id == call.ArgAt<Guid>(0)));
        _users.GetByIdsAsync(Arg.Any<IEnumerable<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var ids = call.ArgAt<IEnumerable<Guid>>(0).ToHashSet();
                return (IReadOnlyList<User>)_people.Where(u => ids.Contains(u.Id)).ToList();
            });
        _groups.GetForUserAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(Array.Empty<Group>());

        _sut = new AccountDeletionService(
            _users, _groups, _expenses, _settlements, _unitOfWork, _hasher, new DeleteAccountRequestValidator(),
            new RefreshTokens(new InMemoryRefreshTokens(), _unitOfWork, TimeProvider.System),
            _receipts, NullLogger<AccountDeletionService>.Instance);
    }

    private User Person(string name, string email)
    {
        var user = User.Create(name, email, "hashed:Passw0rd!");
        user.ConfirmEmail();
        _people.Add(user);
        return user;
    }

    private Group GroupWith(User creator, IEnumerable<User> others, params Expense[] groupExpenses) =>
        GroupWith(creator, others, _ => groupExpenses);

    private Group GroupWith(User creator, IEnumerable<User> others, Func<Group, Expense[]> groupExpenses)
    {
        var group = Group.Create("Trip", creator.Id, "BRL");
        foreach (var user in others)
        {
            group.AddMember(user.Id);
        }

        _expenses.GetByGroupAsync(group.Id, Arg.Any<CancellationToken>()).Returns(groupExpenses(group));
        _settlements.GetByGroupAsync(group.Id, Arg.Any<CancellationToken>()).Returns(Array.Empty<Settlement>());
        return group;
    }

    private void Belongs(User user, params Group[] groups) =>
        _groups.GetForUserAsync(user.Id, Arg.Any<CancellationToken>()).Returns(groups);

    private Task Delete(User user, string password = "Passw0rd!") =>
        _sut.DeleteAsync(user.Id, new DeleteAccountRequest(password), Ct);

    [Fact]
    public async Task DeleteAsync_ErasesTheAccountButKeepsTheName()
    {
        _alice.ChangePixKey("alice@example.com");

        await Delete(_alice);

        _alice.IsDeleted.Should().BeTrue();
        _alice.Name.Should().Be("Alice");
        _alice.Email.Should().NotContain("alice@example.com");
        _alice.PixKey.Should().BeNull();
        _alice.PasswordHash.Should().BeEmpty();
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task DeleteAsync_WithAWrongPassword_FailsOnThatFieldAndChangesNothing()
    {
        var act = () => Delete(_alice, "Wrong1234");

        (await act.Should().ThrowAsync<ValidationException>()).Which.Errors.Should()
            .ContainSingle(e => e.PropertyName == "Password");
        _alice.IsDeleted.Should().BeFalse();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_ForADemoPerson_IsForbidden()
    {
        var demo = User.CreateDemo("Alice", "alice.abc@demo.quites.dev", "hashed:Passw0rd!", Guid.NewGuid());
        _people.Add(demo);

        var act = () => Delete(demo);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task DeleteAsync_WithZeroBalance_LeavesTheGroup()
    {
        var group = GroupWith(_alice, [_bob, _carol]);
        Belongs(_bob, group);

        await Delete(_bob);

        group.IsMember(_bob.Id).Should().BeFalse();
        group.OwnerUserId.Should().Be(_alice.Id);
    }

    [Fact]
    public async Task DeleteAsync_AsTheLastMember_DeletesTheGroup()
    {
        var group = GroupWith(_alice, []);
        Belongs(_alice, group);

        await Delete(_alice);

        _groups.Received(1).Remove(group);
    }

    [Fact]
    public async Task DeleteAsync_WithMoneyToSettle_StaysInTheGroupSoBalancesStillAddUp()
    {
        var group = GroupWith(_alice, [_bob], g => [Expense.Create(g, "Dinner", 90m, Today, _alice.Id)]);
        Belongs(_bob, group);

        await Delete(_bob);

        group.IsMember(_bob.Id).Should().BeTrue();
        _bob.IsDeleted.Should().BeTrue();
        _groups.DidNotReceive().Remove(Arg.Any<Group>());
    }

    [Fact]
    public async Task DeleteAsync_AsManagerWithZeroBalance_HandsTheGroupToTheNextMember()
    {
        var group = GroupWith(_alice, [_bob, _carol]);
        Belongs(_alice, group);

        await Delete(_alice);

        group.OwnerUserId.Should().Be(_bob.Id);
    }

    [Fact]
    public async Task DeleteAsync_AsManagerWithMoneyToSettle_StillHandsTheGroupOver()
    {
        var group = GroupWith(_alice, [_bob, _carol], g => [Expense.Create(g, "Dinner", 90m, Today, _alice.Id)]);
        Belongs(_alice, group);

        await Delete(_alice);

        group.IsMember(_alice.Id).Should().BeTrue();
        group.OwnerUserId.Should().Be(_bob.Id);
    }

    [Fact]
    public async Task DeleteAsync_AsManager_SkipsMembersWhoAlsoDeletedTheirAccount()
    {
        // Bob joined first but already deleted his account (he stayed because he owed money).
        var group = GroupWith(_alice, [_bob, _carol], g => [Expense.Create(g, "Dinner", 90m, Today, _alice.Id)]);
        _bob.Delete();
        Belongs(_alice, group);

        await Delete(_alice);

        group.OwnerUserId.Should().Be(_carol.Id);
    }

    [Fact]
    public async Task DeleteAsync_DeletesTheProfilePhoto()
    {
        _alice.ChangePhoto("photos/users/a/1.jpg");
        _receipts.IsAvailable.Returns(true);

        await Delete(_alice);

        _alice.PhotoKey.Should().BeNull();
        await _receipts.Received(1).DeleteAsync("photos/users/a/1.jpg", Arg.Any<CancellationToken>());
    }
}
