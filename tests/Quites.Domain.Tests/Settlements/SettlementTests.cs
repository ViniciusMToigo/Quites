using FluentAssertions;
using Quites.Domain.Common;
using Quites.Domain.Groups;
using Quites.Domain.Settlements;
using static Quites.Domain.Tests.TestData;

namespace Quites.Domain.Tests.Settlements;

public class SettlementTests
{
    [Fact]
    public void Create_RecordsWhoPaidWhom()
    {
        var group = GroupWith(Alice, Bob);

        var settlement = Settlement.Create(group, Bob, Alice, 30m, Today);

        settlement.Id.Should().NotBeEmpty();
        settlement.Should().BeEquivalentTo(new { GroupId = group.Id, FromUserId = Bob, ToUserId = Alice, Amount = 30m, Date = Today });
    }

    [Fact]
    public void Create_WithSomeoneOutsideTheGroup_Throws()
    {
        var group = GroupWith(Alice, Bob);

        var act = () => Settlement.Create(group, Dave, Alice, 30m, Today);

        act.Should().Throw<DomainException>().WithMessage("*members of the group*");
    }

    [Fact]
    public void Create_PayingYourself_Throws()
    {
        var group = GroupWith(Alice, Bob);

        var act = () => Settlement.Create(group, Alice, Alice, 30m, Today);

        act.Should().Throw<DomainException>().WithMessage("*pay themselves*");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("10.005")]
    public void Create_WithInvalidAmount_Throws(string amount)
    {
        var group = GroupWith(Alice, Bob);

        var act = () => Settlement.Create(group, Bob, Alice, Dec(amount), Today);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_InCurrencyWithoutCents_RejectsCents()
    {
        var group = Group.Create("Tokyo", Alice, "JPY");
        group.AddMember(Bob);

        var act = () => Settlement.Create(group, Bob, Alice, 100.50m, Today);

        act.Should().Throw<DomainException>().WithMessage("*whole number*");
    }

    [Fact]
    public void Create_InGroupWithoutCurrency_Throws()
    {
        var group = Group.Create("House", Alice);
        group.AddMember(Bob);

        var act = () => Settlement.Create(group, Bob, Alice, 30m, Today);

        act.Should().Throw<DomainException>().WithMessage("*currency*");
    }
}
