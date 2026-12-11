using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Quites.Application.Abstractions.Email;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Abstractions.Storage;
using Quites.Application.Common.Exceptions;
using Quites.Application.Groups;
using Quites.Domain.Common;
using Quites.Domain.Expenses;
using Quites.Domain.Groups;
using Quites.Domain.Settlements;
using Quites.Domain.Users;
using static Quites.Application.Tests.TestData;

namespace Quites.Application.Tests.Groups;

public class GroupServiceTests
{
    private readonly IGroupRepository _groups = Substitute.For<IGroupRepository>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IExpenseRepository _expenses = Substitute.For<IExpenseRepository>();
    private readonly ISettlementRepository _settlements = Substitute.For<ISettlementRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IEmailSender _emails = Substitute.For<IEmailSender>();
    private readonly IAppLinks _links = Substitute.For<IAppLinks>();
    private readonly IFileStorage _receipts = Substitute.For<IFileStorage>();
    private readonly GroupService _sut;

    public GroupServiceTests()
    {
        _users.ResolvesKnownUsers();
        _sut = new GroupService(
            _groups,
            _users,
            _expenses,
            _settlements,
            _unitOfWork,
            new CreateGroupRequestValidator(),
            new UpdateGroupRequestValidator(),
            new AddMemberRequestValidator(),
            new TransferOwnershipRequestValidator(),
            _emails,
            _links,
            _receipts,
            NullLogger<GroupService>.Instance);
    }

    private Group StoredGroup(User creator, params User[] others)
    {
        var group = GroupOf(creator, others);
        _groups.GetByIdAsync(group.Id, Ct).Returns(group);
        return group;
    }

    [Fact]
    public async Task CreateAsync_CreatesGroupWithCurrentUserAsOnlyMember()
    {
        var result = await _sut.CreateAsync(Alice.Id, new CreateGroupRequest("Trip to Floripa", "BRL"), Ct);

        result.Name.Should().Be("Trip to Floripa");
        result.OwnerUserId.Should().Be(Alice.Id);
        result.Members.Should().ContainSingle().Which.Name.Should().Be("Alice");
        _groups.Received(1).Add(Arg.Is<Group>(g => g.Id == result.Id && g.IsMember(Alice.Id)));
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task CreateAsync_WithBlankName_ThrowsValidationAndSavesNothing()
    {
        var act = () => _sut.CreateAsync(Alice.Id, new CreateGroupRequest("", "BRL"), Ct);

        await act.Should().ThrowAsync<ValidationException>();
        _groups.DidNotReceive().Add(Arg.Any<Group>());
    }

    [Fact]
    public async Task ListMineAsync_ReturnsSummariesOfTheUsersGroups()
    {
        var trip = GroupOf(Alice, Bob, Carol);
        var house = GroupOf(Bob, Alice);
        _groups.GetForUserAsync(Alice.Id, Ct).Returns(new[] { trip, house });

        var result = await _sut.ListMineAsync(Alice.Id, Ct);

        result.Should().BeEquivalentTo(new[]
        {
            new GroupSummaryDto(trip.Id, trip.Name, 3, "BRL"),
            new GroupSummaryDto(house.Id, house.Name, 2, "BRL"),
        });
    }

    [Fact]
    public async Task GetAsync_AsMember_ReturnsGroupWithMemberDetails()
    {
        var group = StoredGroup(Alice, Bob);

        var result = await _sut.GetAsync(Bob.Id, group.Id, Ct);

        result.Id.Should().Be(group.Id);
        result.Members.Select(m => m.Name).Should().BeEquivalentTo(new[] { "Alice", "Bob" });
    }

    [Fact]
    public async Task GetAsync_AsNonMember_ThrowsNotFound()
    {
        var group = StoredGroup(Alice, Bob);

        var act = () => _sut.GetAsync(Dave.Id, group.Id, Ct);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetAsync_UnknownGroup_ThrowsNotFound()
    {
        var act = () => _sut.GetAsync(Alice.Id, Guid.NewGuid(), Ct);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateAsync_AsCreator_RenamesAndSaves()
    {
        var group = StoredGroup(Alice, Bob);

        var result = await _sut.UpdateAsync(Alice.Id, group.Id, new UpdateGroupRequest("Beach house", "BRL"), Ct);

        result.Name.Should().Be("Beach house");
        group.Name.Should().Be("Beach house");
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task UpdateAsync_AsMemberWhoIsNotCreator_ThrowsForbidden()
    {
        var group = StoredGroup(Alice, Bob);

        var act = () => _sut.UpdateAsync(Bob.Id, group.Id, new UpdateGroupRequest("Beach house", "BRL"), Ct);

        await act.Should().ThrowAsync<ForbiddenException>();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_AsCreator_RemovesAndSaves()
    {
        var group = StoredGroup(Alice, Bob);

        await _sut.DeleteAsync(Alice.Id, group.Id, Ct);

        _groups.Received(1).Remove(group);
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task DeleteAsync_AsMemberWhoIsNotCreator_ThrowsForbidden()
    {
        var group = StoredGroup(Alice, Bob);

        var act = () => _sut.DeleteAsync(Bob.Id, group.Id, Ct);

        await act.Should().ThrowAsync<ForbiddenException>();
        _groups.DidNotReceive().Remove(Arg.Any<Group>());
    }

    [Fact]
    public async Task AddMemberAsync_WithRegisteredEmail_AddsUserAndSaves()
    {
        var group = StoredGroup(Alice);
        _users.GetByEmailAsync("bob@example.com", Ct).Returns(Bob);

        var result = await _sut.AddMemberAsync(Alice.Id, group.Id, new AddMemberRequest(" Bob@Example.com "), null, Ct);

        result.Members.Select(m => m.Id).Should().Contain(Bob.Id);
        group.IsMember(Bob.Id).Should().BeTrue();
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task AddMemberAsync_WithAnEmailWithoutAccount_InvitesThem()
    {
        var group = StoredGroup(Alice);
        _users.GetByEmailAsync("ghost@example.com", Ct).Returns((User?)null);
        _links.SignUp("ghost@example.com").Returns("https://app.test/register?email=ghost%40example.com");

        var result = await _sut.AddMemberAsync(Alice.Id, group.Id, new AddMemberRequest("Ghost@Example.com"), "pt-BR", Ct);

        var invited = result.Members.Should().ContainSingle(m => m.Email == "ghost@example.com").Subject;
        invited.Name.Should().Be("ghost");
        invited.EmailConfirmed.Should().BeFalse();
        _users.Received(1).Add(Arg.Is<User>(u => u.Email == "ghost@example.com" && u.IsInvited));
        await _emails.Received(1).SendAsync(
            Arg.Is<EmailMessage>(m =>
                m.ToEmail == "ghost@example.com"
                && m.Subject == "Alice adicionou você em \"Trip to Floripa\" no Quites"
                && m.TextBody.Contains("https://app.test/register?email=ghost%40example.com")),
            Ct);
    }

    [Fact]
    public async Task AddMemberAsync_WithAName_UsesItForTheInvitedPerson()
    {
        var group = StoredGroup(Alice);

        var result = await _sut.AddMemberAsync(Alice.Id, group.Id, new AddMemberRequest("ghost@example.com", "Gaspar"), null, Ct);

        result.Members.Should().Contain(m => m.Name == "Gaspar" && !m.EmailConfirmed);
    }

    [Fact]
    public async Task AddMemberAsync_RegisteredUser_IsNotEmailed()
    {
        var group = StoredGroup(Alice);
        _users.GetByEmailAsync("bob@example.com", Ct).Returns(Bob);

        await _sut.AddMemberAsync(Alice.Id, group.Id, new AddMemberRequest("bob@example.com"), null, Ct);

        await _emails.DidNotReceive().SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddMemberAsync_WhenTheInvitationCantBeSent_StillAddsThePerson()
    {
        var group = StoredGroup(Alice);
        _emails.SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new EmailDeliveryException("down")));

        var result = await _sut.AddMemberAsync(Alice.Id, group.Id, new AddMemberRequest("ghost@example.com"), null, Ct);

        result.Members.Should().Contain(m => m.Email == "ghost@example.com");
    }

    [Fact]
    public async Task AddMemberAsync_WhenUserIsAlreadyMember_ThrowsDomainError()
    {
        var group = StoredGroup(Alice, Bob);
        _users.GetByEmailAsync("bob@example.com", Ct).Returns(Bob);

        var act = () => _sut.AddMemberAsync(Alice.Id, group.Id, new AddMemberRequest("bob@example.com"), null, Ct);

        await act.Should().ThrowAsync<DomainException>();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddMemberAsync_AsNonMember_ThrowsNotFound()
    {
        var group = StoredGroup(Alice);

        var act = () => _sut.AddMemberAsync(Dave.Id, group.Id, new AddMemberRequest("bob@example.com"), null, Ct);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_UsesTheRequestedCurrency()
    {
        var result = await _sut.CreateAsync(Alice.Id, new CreateGroupRequest("Trip to Tokyo", "jpy"), Ct);

        result.Currency.Should().Be("JPY");
    }

    [Fact]
    public async Task UpdateAsync_ChangesTheCurrencyWhileTheGroupHasNoExpenses()
    {
        var group = StoredGroup(Alice, Bob);
        _expenses.AnyInGroupAsync(group.Id, Ct).Returns(false);

        var result = await _sut.UpdateAsync(Alice.Id, group.Id, new UpdateGroupRequest(group.Name, "USD"), Ct);

        result.Currency.Should().Be("USD");
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task UpdateAsync_CurrencyOfAGroupWithExpenses_ThrowsConflictAndChangesNothing()
    {
        var group = StoredGroup(Alice, Bob);
        _expenses.AnyInGroupAsync(group.Id, Ct).Returns(true);

        var act = () => _sut.UpdateAsync(Alice.Id, group.Id, new UpdateGroupRequest("Renamed", "USD"), Ct);

        await act.Should().ThrowAsync<ConflictException>();
        group.Currency.Should().Be("BRL");
        group.Name.Should().NotBe("Renamed");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_SameCurrency_RenamesEvenWithExpenses()
    {
        var group = StoredGroup(Alice, Bob);
        _expenses.AnyInGroupAsync(group.Id, Ct).Returns(true);

        var result = await _sut.UpdateAsync(Alice.Id, group.Id, new UpdateGroupRequest("Renamed", "brl"), Ct);

        result.Name.Should().Be("Renamed");
    }

    [Fact]
    public async Task UpdateAsync_CurrencyOfAGroupWithPayments_ThrowsConflict()
    {
        var group = StoredGroup(Alice, Bob);
        _expenses.AnyInGroupAsync(group.Id, Ct).Returns(false);
        _settlements.AnyInGroupAsync(group.Id, Ct).Returns(true);

        var act = () => _sut.UpdateAsync(Alice.Id, group.Id, new UpdateGroupRequest(group.Name, "USD"), Ct);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task UpdateAsync_WithoutCurrency_KeepsTheCurrentOne()
    {
        var group = StoredGroup(Alice, Bob);

        var result = await _sut.UpdateAsync(Alice.Id, group.Id, new UpdateGroupRequest("Renamed"), Ct);

        result.Name.Should().Be("Renamed");
        result.Currency.Should().Be("BRL");
    }

    [Fact]
    public async Task AddMemberAsync_PersonOfADemoCopy_IsInvisibleToRealUsers()
    {
        var group = StoredGroup(Alice);
        var demoBob = User.CreateDemo("Bob", "bob.abc@demo.quites.dev", "hash", Guid.NewGuid());
        _users.GetByEmailAsync(demoBob.Email, Ct).Returns(demoBob);
        _users.GetByIdAsync(Alice.Id, Ct).Returns(Alice);

        var act = () => _sut.AddMemberAsync(Alice.Id, group.Id, new AddMemberRequest(demoBob.Email), null, Ct);

        await act.Should().ThrowAsync<NotFoundException>();
        group.IsMember(demoBob.Id).Should().BeFalse();
    }

    [Fact]
    public async Task AddMemberAsync_FromADemoCopy_CannotReachRealUsers()
    {
        var sandboxId = Guid.NewGuid();
        var demoAlice = User.CreateDemo("Alice", "alice.abc@demo.quites.dev", "hash", sandboxId);
        var group = Group.Create("Demo trip", demoAlice.Id, "BRL");
        _groups.GetByIdAsync(group.Id, Ct).Returns(group);
        _users.GetByIdAsync(demoAlice.Id, Ct).Returns(demoAlice);
        _users.GetByEmailAsync("bob@example.com", Ct).Returns(Bob);

        var act = () => _sut.AddMemberAsync(demoAlice.Id, group.Id, new AddMemberRequest("bob@example.com"), null, Ct);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    private void WithExpenses(Group group, params Expense[] groupExpenses)
    {
        _expenses.GetByGroupAsync(group.Id, Ct).Returns(groupExpenses);
        _settlements.GetByGroupAsync(group.Id, Ct).Returns(Array.Empty<Settlement>());
    }

    [Fact]
    public async Task RemoveMemberAsync_LeavingWithZeroBalance_RemovesThemAndSaves()
    {
        var group = StoredGroup(Alice, Bob, Carol);
        WithExpenses(group);

        await _sut.RemoveMemberAsync(Bob.Id, group.Id, Bob.Id, Ct);

        group.IsMember(Bob.Id).Should().BeFalse();
        _groups.DidNotReceive().Remove(Arg.Any<Group>());
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task RemoveMemberAsync_LeavingWhileOwingMoney_ThrowsConflictAndSavesNothing()
    {
        var group = StoredGroup(Alice, Bob);
        WithExpenses(group, Expense.Create(group, "Dinner", 90m, Today, Alice.Id));

        var act = () => _sut.RemoveMemberAsync(Bob.Id, group.Id, Bob.Id, Ct);

        await act.Should().ThrowAsync<ConflictException>().WithMessage("*before leaving*");
        group.IsMember(Bob.Id).Should().BeTrue();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task RemoveMemberAsync_SettledUp_AllowsLeaving()
    {
        var group = StoredGroup(Alice, Bob);
        _expenses.GetByGroupAsync(group.Id, Ct).Returns(new[] { Expense.Create(group, "Dinner", 90m, Today, Alice.Id) });
        _settlements.GetByGroupAsync(group.Id, Ct)
            .Returns(new[] { Settlement.Create(group, Bob.Id, Alice.Id, 45m, Today) });

        await _sut.RemoveMemberAsync(Bob.Id, group.Id, Bob.Id, Ct);

        group.IsMember(Bob.Id).Should().BeFalse();
    }

    [Fact]
    public async Task RemoveMemberAsync_ManagerRemovesSomeone_RemovesThem()
    {
        var group = StoredGroup(Alice, Bob);
        WithExpenses(group);

        await _sut.RemoveMemberAsync(Alice.Id, group.Id, Bob.Id, Ct);

        group.IsMember(Bob.Id).Should().BeFalse();
    }

    [Fact]
    public async Task RemoveMemberAsync_NonManagerRemovesSomeoneElse_ThrowsForbidden()
    {
        var group = StoredGroup(Alice, Bob, Carol);
        WithExpenses(group);

        var act = () => _sut.RemoveMemberAsync(Bob.Id, group.Id, Carol.Id, Ct);

        await act.Should().ThrowAsync<ForbiddenException>();
        group.IsMember(Carol.Id).Should().BeTrue();
    }

    [Fact]
    public async Task RemoveMemberAsync_SomeoneNotInTheGroup_ThrowsNotFound()
    {
        var group = StoredGroup(Alice, Bob);
        WithExpenses(group);

        var act = () => _sut.RemoveMemberAsync(Alice.Id, group.Id, Dave.Id, Ct);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task RemoveMemberAsync_ManagerLeaves_TheNextMemberTakesOver()
    {
        var group = StoredGroup(Alice, Bob, Carol);
        WithExpenses(group);

        await _sut.RemoveMemberAsync(Alice.Id, group.Id, Alice.Id, Ct);

        group.OwnerUserId.Should().Be(Bob.Id);
    }

    [Fact]
    public async Task RemoveMemberAsync_LastMemberLeaves_DeletesTheGroup()
    {
        var group = StoredGroup(Alice);
        WithExpenses(group);

        await _sut.RemoveMemberAsync(Alice.Id, group.Id, Alice.Id, Ct);

        _groups.Received(1).Remove(group);
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task TransferOwnershipAsync_AsManager_HandsTheGroupOver()
    {
        var group = StoredGroup(Alice, Bob);

        var result = await _sut.TransferOwnershipAsync(Alice.Id, group.Id, new TransferOwnershipRequest(Bob.Id), Ct);

        result.OwnerUserId.Should().Be(Bob.Id);
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task TransferOwnershipAsync_AsOtherMember_ThrowsForbidden()
    {
        var group = StoredGroup(Alice, Bob);

        var act = () => _sut.TransferOwnershipAsync(Bob.Id, group.Id, new TransferOwnershipRequest(Bob.Id), Ct);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task TransferOwnershipAsync_ToSomeoneOutside_ThrowsDomainException()
    {
        var group = StoredGroup(Alice, Bob);

        var act = () => _sut.TransferOwnershipAsync(Alice.Id, group.Id, new TransferOwnershipRequest(Dave.Id), Ct);

        await act.Should().ThrowAsync<DomainException>();
        group.OwnerUserId.Should().Be(Alice.Id);
    }

    [Fact]
    public async Task GetInviteAsync_CreatesTheCodeOnceAndKeepsIt()
    {
        var group = StoredGroup(Alice, Bob);

        var first = await _sut.GetInviteAsync(Bob.Id, group.Id, Ct);
        var second = await _sut.GetInviteAsync(Alice.Id, group.Id, Ct);

        first.Code.Should().HaveLength(Group.InviteCodeLength).And.MatchRegex("^[A-Za-z0-9_-]+$");
        second.Code.Should().Be(first.Code);
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task ResetInviteAsync_ByTheManager_ReplacesTheCode()
    {
        var group = StoredGroup(Alice, Bob);
        var old = (await _sut.GetInviteAsync(Alice.Id, group.Id, Ct)).Code;

        var fresh = await _sut.ResetInviteAsync(Alice.Id, group.Id, Ct);

        fresh.Code.Should().NotBe(old);
    }

    [Fact]
    public async Task ResetInviteAsync_BySomeoneElse_IsForbidden()
    {
        var group = StoredGroup(Alice, Bob);

        var act = () => _sut.ResetInviteAsync(Bob.Id, group.Id, Ct);

        await act.Should().ThrowAsync<ForbiddenException>();
    }

    private Group GroupWithInvite(User creator, params User[] others)
    {
        var group = StoredGroup(creator, others);
        group.ChangeInviteCode("abcdefghijklmnopqrstuv");
        _groups.GetByInviteCodeAsync("abcdefghijklmnopqrstuv", Ct).Returns(group);
        return group;
    }

    [Fact]
    public async Task JoinAsync_AddsTheUserToTheGroup()
    {
        var group = GroupWithInvite(Alice, Bob);

        var preview = await _sut.PreviewInviteAsync(Carol.Id, "abcdefghijklmnopqrstuv", Ct);
        var result = await _sut.JoinAsync(Carol.Id, "abcdefghijklmnopqrstuv", Ct);

        preview.Should().Be(new InvitePreviewDto(group.Id, "Trip to Floripa", 2, false));
        group.IsMember(Carol.Id).Should().BeTrue();
        result.Members.Should().Contain(m => m.Id == Carol.Id);
        await _unitOfWork.Received(1).SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task JoinAsync_WhenAlreadyAMember_ChangesNothing()
    {
        GroupWithInvite(Alice, Bob);

        await _sut.JoinAsync(Bob.Id, "abcdefghijklmnopqrstuv", Ct);

        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task JoinAsync_WithAWrongCode_ThrowsNotFound()
    {
        GroupWithInvite(Alice, Bob);

        var act = () => _sut.JoinAsync(Carol.Id, "zzzzzzzzzzzzzzzzzzzzzz", Ct);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task JoinAsync_AsADemoPerson_ThrowsNotFound()
    {
        var group = GroupWithInvite(Alice, Bob);
        var demo = User.CreateDemo("Alice", "alice.abc@demo.quites.dev", "hash", Guid.NewGuid());
        _users.GetByIdAsync(demo.Id, Arg.Any<CancellationToken>()).Returns(demo);

        var act = () => _sut.JoinAsync(demo.Id, "abcdefghijklmnopqrstuv", Ct);

        await act.Should().ThrowAsync<NotFoundException>();
        group.IsMember(demo.Id).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_DeletesTheReceiptFilesToo()
    {
        var group = StoredGroup(Alice, Bob);
        var dinner = Expense.Create(group, "Dinner", 90m, Today, Alice.Id);
        dinner.AttachReceipt("receipts/a/b/c.jpg", "image/jpeg");
        WithExpenses(group, dinner);
        _receipts.IsAvailable.Returns(true);

        await _sut.DeleteAsync(Alice.Id, group.Id, Ct);

        await _receipts.Received(1).DeleteAsync("receipts/a/b/c.jpg", Arg.Any<CancellationToken>());
    }
}
