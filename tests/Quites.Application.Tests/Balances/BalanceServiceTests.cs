using FluentAssertions;
using NSubstitute;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Balances;
using Quites.Application.Common.Exceptions;
using Quites.Domain.Expenses;
using Quites.Domain.Groups;
using Quites.Domain.Settlements;
using Quites.Domain.Users;
using static Quites.Application.Tests.TestData;

namespace Quites.Application.Tests.Balances;

public class BalanceServiceTests
{
    private readonly IGroupRepository _groups = Substitute.For<IGroupRepository>();
    private readonly IExpenseRepository _expenses = Substitute.For<IExpenseRepository>();
    private readonly ISettlementRepository _settlements = Substitute.For<ISettlementRepository>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly BalanceService _sut;
    private readonly Group _group;

    public BalanceServiceTests()
    {
        _group = GroupOf(Alice, Bob, Carol);
        _groups.GetByIdAsync(_group.Id, Ct).Returns(_group);
        _users.ResolvesKnownUsers();
        _sut = new BalanceService(_groups, _expenses, _settlements, _users);
    }

    [Fact]
    public async Task GetAsync_ReturnsNamedBalancesAndSuggestedTransfers()
    {
        var dinner = Expense.Create(_group, "Dinner", 90m, Today, Alice.Id);
        _expenses.GetByGroupAsync(_group.Id, Ct).Returns(new[] { dinner });

        var result = await _sut.GetAsync(Bob.Id, _group.Id, Ct);

        result.GroupId.Should().Be(_group.Id);
        result.Balances.Should().BeEquivalentTo(new[]
        {
            new MemberBalanceDto(Alice.Id, "Alice", 60m),
            new MemberBalanceDto(Bob.Id, "Bob", -30m),
            new MemberBalanceDto(Carol.Id, "Carol", -30m),
        });
        result.SuggestedTransfers.Should().BeEquivalentTo(new[]
        {
            new TransferDto(Bob.Id, "Bob", Alice.Id, "Alice", 30m),
            new TransferDto(Carol.Id, "Carol", Alice.Id, "Alice", 30m),
        });
    }

    [Fact]
    public async Task GetAsync_WithNoExpenses_ReturnsZeroBalancesAndNoTransfers()
    {
        _expenses.GetByGroupAsync(_group.Id, Ct).Returns(Array.Empty<Expense>());

        var result = await _sut.GetAsync(Alice.Id, _group.Id, Ct);

        result.Balances.Should().HaveCount(3).And.OnlyContain(b => b.Amount == 0m);
        result.SuggestedTransfers.Should().BeEmpty();
    }

    [Fact]
    public async Task GetAsync_AsNonMember_ThrowsNotFound()
    {
        var act = () => _sut.GetAsync(Dave.Id, _group.Id, Ct);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task GetAsync_CountsRecordedPayments()
    {
        var dinner = Expense.Create(_group, "Dinner", 90m, Today, Alice.Id);
        _expenses.GetByGroupAsync(_group.Id, Ct).Returns(new[] { dinner });
        _settlements.GetByGroupAsync(_group.Id, Ct)
            .Returns(new[] { Settlement.Create(_group, Bob.Id, Alice.Id, 30m, Today) });

        var result = await _sut.GetAsync(Alice.Id, _group.Id, Ct);

        result.Balances.Single(b => b.UserId == Bob.Id).Amount.Should().Be(0m);
        result.SuggestedTransfers.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new TransferDto(Carol.Id, "Carol", Alice.Id, "Alice", 30m));
    }

    /// <summary>Paula is owed 30 by Bob and by Carol in a group in reais, and has a Pix key.</summary>
    private async Task<GroupBalancesDto> PaulaIsOwed(Guid viewerId, string currency = "BRL")
    {
        var paula = User.Create("Paula", "paula@example.com", "hash");
        paula.ChangePixKey("paula@example.com");
        _users.Add(paula); // the fake repository resolves users added to it

        var group = Group.Create("Trip", paula.Id, currency);
        group.AddMember(Bob.Id);
        group.AddMember(Carol.Id);
        _groups.GetByIdAsync(group.Id, Ct).Returns(group);
        _expenses.GetByGroupAsync(group.Id, Ct).Returns(new[] { Expense.Create(group, "Dinner", 90m, Today, paula.Id) });

        return await _sut.GetAsync(viewerId == Guid.Empty ? paula.Id : viewerId, group.Id, Ct);
    }

    [Fact]
    public async Task GetAsync_ShowsThePixKeyOnlyOnTheViewersOwnPayments()
    {
        var result = await PaulaIsOwed(Bob.Id);

        result.SuggestedTransfers.Single(t => t.FromUserId == Bob.Id).ToPixKey.Should().Be("paula@example.com");
        result.SuggestedTransfers.Single(t => t.FromUserId == Carol.Id).ToPixKey.Should().BeNull();
    }

    [Fact]
    public async Task GetAsync_HidesThePixKeyFromThePersonWhoIsOwed()
    {
        var result = await PaulaIsOwed(Guid.Empty);

        result.SuggestedTransfers.Should().OnlyContain(t => t.ToPixKey == null);
    }

    [Fact]
    public async Task GetAsync_HidesThePixKeyInGroupsNotInReais()
    {
        var result = await PaulaIsOwed(Bob.Id, "USD");

        result.SuggestedTransfers.Should().OnlyContain(t => t.ToPixKey == null);
    }
}
