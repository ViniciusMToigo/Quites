using FluentAssertions;
using Quites.Domain.Common;
using Quites.Domain.Groups;
using static Quites.Domain.Tests.TestData;

namespace Quites.Domain.Tests.Groups;

public class GroupTests
{
    [Fact]
    public void Create_AddsCreatorAsOnlyMember()
    {
        var group = Group.Create("Trip to Floripa", Alice);

        group.Id.Should().NotBeEmpty();
        group.Name.Should().Be("Trip to Floripa");
        group.OwnerUserId.Should().Be(Alice);
        group.Members.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { GroupId = group.Id, UserId = Alice });
    }

    [Fact]
    public void Create_TrimsName()
    {
        var group = Group.Create("  House  ", Alice);

        group.Name.Should().Be("House");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankName_Throws(string name)
    {
        var act = () => Group.Create(name, Alice);

        act.Should().Throw<DomainException>().WithMessage("*name*");
    }

    [Fact]
    public void Create_WithNameTooLong_Throws()
    {
        var act = () => Group.Create(new string('a', Group.MaxNameLength + 1), Alice);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_WithEmptyCreator_Throws()
    {
        var act = () => Group.Create("House", Guid.Empty);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void AddMember_AddsUserToGroup()
    {
        var group = Group.Create("House", Alice);

        group.AddMember(Bob);

        group.Members.Select(m => m.UserId).Should().BeEquivalentTo(new[] { Alice, Bob });
        group.IsMember(Bob).Should().BeTrue();
    }

    [Fact]
    public void AddMember_WhenAlreadyMember_Throws()
    {
        var group = Group.Create("House", Alice);

        var act = () => group.AddMember(Alice);

        act.Should().Throw<DomainException>().WithMessage("*already*");
    }

    [Fact]
    public void AddMember_WithEmptyId_Throws()
    {
        var group = Group.Create("House", Alice);

        var act = () => group.AddMember(Guid.Empty);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void IsMember_ForStranger_ReturnsFalse()
    {
        var group = Group.Create("House", Alice);

        group.IsMember(Bob).Should().BeFalse();
    }

    [Fact]
    public void Rename_ChangesName()
    {
        var group = Group.Create("House", Alice);

        group.Rename("  Beach house ");

        group.Name.Should().Be("Beach house");
    }

    [Fact]
    public void Rename_WithBlankName_Throws()
    {
        var group = Group.Create("House", Alice);

        var act = () => group.Rename(" ");

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_WithoutCurrency_LeavesItToBeChosenLater()
    {
        Group.Create("House", Alice).Currency.Should().BeNull();
    }

    [Fact]
    public void Create_WithCurrency_NormalizesTheCode()
    {
        Group.Create("Trip to Buenos Aires", Alice, " ars ").Currency.Should().Be("ARS");
    }

    [Theory]
    [InlineData("")]
    [InlineData("XYZ")]
    [InlineData("real")]
    public void Create_WithUnsupportedCurrency_Throws(string currency)
    {
        var act = () => Group.Create("House", Alice, currency);

        act.Should().Throw<DomainException>().WithMessage("*currency*not supported*");
    }

    [Fact]
    public void ChangeCurrency_SetsTheNewCurrency()
    {
        var group = Group.Create("House", Alice);

        group.ChangeCurrency("usd");

        group.Currency.Should().Be("USD");
    }

    [Fact]
    public void RemoveMember_RemovesThem()
    {
        var group = GroupWith(Alice, Bob, Carol);

        group.RemoveMember(Bob);

        group.Members.Select(m => m.UserId).Should().Equal(Alice, Carol);
        group.OwnerUserId.Should().Be(Alice);
        group.HasMembers.Should().BeTrue();
    }

    [Fact]
    public void RemoveMember_TheManager_HandsTheGroupToWhoJoinedFirst()
    {
        var group = GroupWith(Alice, Carol, Bob);

        group.RemoveMember(Alice);

        group.OwnerUserId.Should().Be(Carol);
    }

    [Fact]
    public void RemoveMember_TheLastOne_LeavesTheGroupEmpty()
    {
        var group = GroupWith(Alice);

        group.RemoveMember(Alice);

        group.HasMembers.Should().BeFalse();
    }

    [Fact]
    public void RemoveMember_NotAMember_Throws()
    {
        var group = GroupWith(Alice, Bob);

        var act = () => group.RemoveMember(Dave);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void TransferOwnership_ToAMember_ChangesTheManager()
    {
        var group = GroupWith(Alice, Bob);

        group.TransferOwnership(Bob);

        group.OwnerUserId.Should().Be(Bob);
    }

    [Fact]
    public void TransferOwnership_ToSomeoneOutside_Throws()
    {
        var group = GroupWith(Alice, Bob);

        var act = () => group.TransferOwnership(Dave);

        act.Should().Throw<DomainException>().WithMessage("*member*");
        group.OwnerUserId.Should().Be(Alice);
    }
    [Fact]
    public void ChangeInviteCode_SetsANewCode()
    {
        var group = Group.Create("Trip", Alice);

        group.InviteCode.Should().BeNull();
        group.ChangeInviteCode("abcdefghijklmnopqrstuv");

        group.InviteCode.Should().Be("abcdefghijklmnopqrstuv");
    }

    [Theory]
    [InlineData("")]
    [InlineData("short")]
    public void ChangeInviteCode_WithAMalformedCode_Throws(string code)
    {
        var group = Group.Create("Trip", Alice);

        var act = () => group.ChangeInviteCode(code);

        act.Should().Throw<DomainException>();
    }
}
