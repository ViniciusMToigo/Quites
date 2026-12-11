using FluentAssertions;
using Quites.Domain.Common;
using Quites.Domain.Expenses;
using Quites.Domain.Groups;
using static Quites.Domain.Tests.TestData;

namespace Quites.Domain.Tests.Expenses;

public class ExpenseTests
{
    [Fact]
    public void Create_SplitsAmountEquallyAmongGroupMembers()
    {
        var group = GroupWith(Alice, Bob, Carol);

        var expense = Expense.Create(group, "Dinner", 90m, Today, Alice);

        expense.Id.Should().NotBeEmpty();
        expense.GroupId.Should().Be(group.Id);
        expense.Description.Should().Be("Dinner");
        expense.Amount.Should().Be(90m);
        expense.Date.Should().Be(Today);
        expense.PaidByUserId.Should().Be(Alice);
        expense.Shares.Should().HaveCount(3)
            .And.OnlyContain(s => s.Amount == 30m && s.ExpenseId == expense.Id);
        expense.Shares.Select(s => s.UserId).Should().BeEquivalentTo(new[] { Alice, Bob, Carol });
    }

    [Fact]
    public void Create_UnevenAmount_SharesAddUpToTotal()
    {
        var group = GroupWith(Alice, Bob, Carol);

        var expense = Expense.Create(group, "Groceries", 100m, Today, Bob);

        expense.Shares.Sum(s => s.Amount).Should().Be(100m);
        expense.Shares.Single(s => s.UserId == Alice).Amount.Should().Be(33.34m);
    }

    [Fact]
    public void Create_TrimsDescription()
    {
        var group = GroupWith(Alice, Bob);

        var expense = Expense.Create(group, "  Taxi  ", 20m, Today, Alice);

        expense.Description.Should().Be("Taxi");
    }

    [Fact]
    public void Create_WhenPayerIsNotMember_Throws()
    {
        var group = GroupWith(Alice, Bob);

        var act = () => Expense.Create(group, "Dinner", 90m, Today, Dave);

        act.Should().Throw<DomainException>().WithMessage("*member*");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-10")]
    [InlineData("10.001")]
    public void Create_WithInvalidAmount_Throws(string amount)
    {
        var group = GroupWith(Alice, Bob);

        var act = () => Expense.Create(group, "Dinner", Dec(amount), Today, Alice);

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankDescription_Throws(string description)
    {
        var group = GroupWith(Alice, Bob);

        var act = () => Expense.Create(group, description, 10m, Today, Alice);

        act.Should().Throw<DomainException>().WithMessage("*description*");
    }

    [Fact]
    public void Create_WithDescriptionTooLong_Throws()
    {
        var group = GroupWith(Alice, Bob);
        var description = new string('a', Expense.MaxDescriptionLength + 1);

        var act = () => Expense.Create(group, description, 10m, Today, Alice);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Update_ChangesValuesAndRecalculatesShares()
    {
        var group = GroupWith(Alice, Bob, Carol);
        var expense = Expense.Create(group, "Dinner", 90m, Today, Alice);
        var newDate = Today.AddDays(-1);

        expense.Update(group, "Dinner and drinks", 120m, newDate, Bob);

        expense.Description.Should().Be("Dinner and drinks");
        expense.Amount.Should().Be(120m);
        expense.Date.Should().Be(newDate);
        expense.PaidByUserId.Should().Be(Bob);
        expense.Shares.Should().HaveCount(3).And.OnlyContain(s => s.Amount == 40m);
    }

    [Fact]
    public void Update_AfterNewMemberJoins_IncludesNewMemberInSplit()
    {
        var group = GroupWith(Alice, Bob);
        var expense = Expense.Create(group, "Rent", 100m, Today, Alice);
        group.AddMember(Carol);

        expense.Update(group, "Rent", 90m, Today, Alice);

        expense.Shares.Select(s => s.UserId).Should().BeEquivalentTo(new[] { Alice, Bob, Carol });
        expense.Shares.Should().OnlyContain(s => s.Amount == 30m);
    }

    [Fact]
    public void Update_WithDifferentGroup_Throws()
    {
        var group = GroupWith(Alice, Bob);
        var otherGroup = GroupWith(Alice, Bob);
        var expense = Expense.Create(group, "Dinner", 90m, Today, Alice);

        var act = () => expense.Update(otherGroup, "Dinner", 90m, Today, Alice);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Update_WhenPayerIsNotMember_Throws()
    {
        var group = GroupWith(Alice, Bob);
        var expense = Expense.Create(group, "Dinner", 90m, Today, Alice);

        var act = () => expense.Update(group, "Dinner", 90m, Today, Dave);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_InGroupWithoutCents_SplitsIntoWholeUnits()
    {
        var group = Group.Create("Trip to Tokyo", Alice, "JPY");
        group.AddMember(Bob);
        group.AddMember(Carol);

        var expense = Expense.Create(group, "Ramen", 2500m, Today, Alice);

        expense.Shares.Select(s => s.Amount).Should().Equal(834m, 833m, 833m);
    }

    [Fact]
    public void Create_InGroupWithoutCents_RejectsCents()
    {
        var group = Group.Create("Trip to Tokyo", Alice, "JPY");

        var act = () => Expense.Create(group, "Ramen", 2500.50m, Today, Alice);

        act.Should().Throw<DomainException>().WithMessage("*whole number*");
    }

    [Fact]
    public void Create_InGroupWithoutCurrency_Throws()
    {
        var group = Group.Create("House", Alice);

        var act = () => Expense.Create(group, "Rent", 100m, Today, Alice);

        act.Should().Throw<DomainException>().WithMessage("*currency*");
    }

    [Fact]
    public void Create_WithSplit_DividesAsGivenAndKeepsTheValues()
    {
        var group = GroupWith(Alice, Bob, Carol);
        var split = new ExpenseSplit(SplitMethod.Percentage, [new SplitPart(Alice, 40m), new SplitPart(Bob, 60m)]);

        var expense = Expense.Create(group, "Electricity", 250m, Today, Alice, split);

        expense.SplitMethod.Should().Be(SplitMethod.Percentage);
        expense.Shares.Should().BeEquivalentTo(new[]
        {
            new { UserId = Alice, Amount = 100m, Value = (decimal?)40m },
            new { UserId = Bob, Amount = 150m, Value = (decimal?)60m },
        });
    }

    [Fact]
    public void Create_WithoutSplit_IsEqualAmongEveryoneWithoutValues()
    {
        var expense = Expense.Create(GroupWith(Alice, Bob), "Dinner", 90m, Today, Alice);

        expense.SplitMethod.Should().Be(SplitMethod.Equal);
        expense.Shares.Should().OnlyContain(s => s.Value == null);
    }

    [Fact]
    public void Create_SplitWithSomeoneOutsideTheGroup_Throws()
    {
        var group = GroupWith(Alice, Bob);

        var act = () => Expense.Create(group, "Dinner", 90m, Today, Alice, ExpenseSplit.EqualAmong([Alice, Dave]));

        act.Should().Throw<DomainException>().WithMessage("*member of the group*");
    }

    [Fact]
    public void Update_ChangingTheSplit_ReplacesSharesAndValues()
    {
        var group = GroupWith(Alice, Bob, Carol);
        var expense = Expense.Create(group, "Dinner", 90m, Today, Alice);

        expense.Update(group, "Dinner", 90m, Today, Alice,
            new ExpenseSplit(SplitMethod.Shares, [new SplitPart(Alice, 2m), new SplitPart(Bob, 1m)]));

        expense.SplitMethod.Should().Be(SplitMethod.Shares);
        expense.Shares.Should().BeEquivalentTo(new[]
        {
            new { UserId = Alice, Amount = 60m, Value = (decimal?)2m },
            new { UserId = Bob, Amount = 30m, Value = (decimal?)1m },
        });
    }

    [Fact]
    public void Update_InvalidSplit_LeavesTheExpenseUntouched()
    {
        var group = GroupWith(Alice, Bob);
        var expense = Expense.Create(group, "Dinner", 90m, Today, Alice);

        var act = () => expense.Update(group, "Lunch", 90m, Today, Alice,
            new ExpenseSplit(SplitMethod.Exact, [new SplitPart(Alice, 10m), new SplitPart(Bob, 10m)]));

        act.Should().Throw<DomainException>();
        expense.Description.Should().Be("Dinner");
        expense.SplitMethod.Should().Be(SplitMethod.Equal);
        expense.Shares.Should().OnlyContain(s => s.Amount == 45m);
    }
    [Fact]
    public void Categorize_AcceptsKnownCategoriesAndNull()
    {
        var expense = Expense.Create(GroupWith(Alice, Bob), "Dinner", 90m, Today, Alice);

        expense.Categorize("restaurants");
        expense.Category.Should().Be("restaurants");

        expense.Categorize(null);
        expense.Category.Should().BeNull();
    }

    [Fact]
    public void Categorize_WithAnUnknownCategory_Throws()
    {
        var expense = Expense.Create(GroupWith(Alice, Bob), "Dinner", 90m, Today, Alice);

        var act = () => expense.Categorize("Restaurants");

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void AttachReceipt_ReturnsThePreviousOneToDelete()
    {
        var expense = Expense.Create(GroupWith(Alice, Bob), "Dinner", 90m, Today, Alice);

        expense.AttachReceipt("receipts/1.jpg", "image/jpeg").Should().BeNull();
        expense.AttachReceipt("receipts/2.pdf", "application/pdf").Should().Be("receipts/1.jpg");

        expense.HasReceipt.Should().BeTrue();
        expense.ReceiptContentType.Should().Be("application/pdf");
        expense.RemoveReceipt().Should().Be("receipts/2.pdf");
        expense.HasReceipt.Should().BeFalse();
    }
}
