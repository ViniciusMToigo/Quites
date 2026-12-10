using FluentAssertions;
using Quites.Domain.Common;
using Quites.Domain.Expenses;
using static Quites.Domain.Tests.TestData;

namespace Quites.Domain.Tests.Expenses;

public class SplitterTests
{
    private static ExpenseSplit SplitOf(SplitMethod method, params (Guid UserId, decimal Value)[] parts) =>
        new(method, parts.Select(p => new SplitPart(p.UserId, p.Value)).ToList());

    private static Dictionary<Guid, decimal> Amounts(IReadOnlyList<Share> shares) =>
        shares.ToDictionary(s => s.UserId, s => s.Amount);

    [Fact]
    public void Equal_AmongChosenPeople_LeavesTheOthersOut()
    {
        var shares = Splitter.Split(100m, ExpenseSplit.EqualAmong([Bob, Alice]));

        Amounts(shares).Should().Equal(new Dictionary<Guid, decimal> { [Alice] = 50m, [Bob] = 50m });
    }

    [Fact]
    public void Exact_KeepsTheGivenAmounts()
    {
        var shares = Splitter.Split(100m, SplitOf(SplitMethod.Exact, (Alice, 40m), (Bob, 25.5m), (Carol, 34.5m)));

        Amounts(shares).Should().Equal(new Dictionary<Guid, decimal> { [Alice] = 40m, [Bob] = 25.5m, [Carol] = 34.5m });
    }

    [Theory]
    [InlineData("40", "50")]
    [InlineData("60", "50")]
    public void Exact_AmountsNotAddingUpToTheTotal_Throws(string alice, string bob)
    {
        var act = () => Splitter.Split(100m, SplitOf(SplitMethod.Exact, (Alice, Dec(alice)), (Bob, Dec(bob))));

        act.Should().Throw<DomainException>().WithMessage("*add up to the expense total*");
    }

    [Fact]
    public void Exact_ZeroAmount_Throws()
    {
        var act = () => Splitter.Split(100m, SplitOf(SplitMethod.Exact, (Alice, 100m), (Bob, 0m)));

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Exact_CentsInACurrencyWithoutCents_Throws()
    {
        var act = () => Splitter.Split(1000m, SplitOf(SplitMethod.Exact, (Alice, 500.5m), (Bob, 499.5m)), decimalPlaces: 0);

        act.Should().Throw<DomainException>().WithMessage("*whole number*");
    }

    [Fact]
    public void Percentage_SplitsProportionally()
    {
        var shares = Splitter.Split(250m, SplitOf(SplitMethod.Percentage, (Alice, 40m), (Bob, 60m)));

        Amounts(shares).Should().Equal(new Dictionary<Guid, decimal> { [Alice] = 100m, [Bob] = 150m });
    }

    [Fact]
    public void Percentage_LeftoverCentsGoToTheLargestFractions_AndAddUpToTheTotal()
    {
        // 10.00 at 33.33 / 33.33 / 33.34 % is 3.333 / 3.333 / 3.334: the cent left over goes to Carol.
        var shares = Splitter.Split(10m, SplitOf(SplitMethod.Percentage, (Alice, 33.33m), (Bob, 33.33m), (Carol, 33.34m)));

        Amounts(shares).Should().Equal(new Dictionary<Guid, decimal> { [Alice] = 3.33m, [Bob] = 3.33m, [Carol] = 3.34m });
    }

    [Theory]
    [InlineData("50", "40")]
    [InlineData("50", "60")]
    public void Percentage_NotAddingUpTo100_Throws(string alice, string bob)
    {
        var act = () => Splitter.Split(100m, SplitOf(SplitMethod.Percentage, (Alice, Dec(alice)), (Bob, Dec(bob))));

        act.Should().Throw<DomainException>().WithMessage("*add up to 100*");
    }

    [Fact]
    public void Shares_SplitsByNumberOfShares()
    {
        // A couple (2 shares) and a single person (1 share).
        var shares = Splitter.Split(90m, SplitOf(SplitMethod.Shares, (Alice, 2m), (Bob, 1m)));

        Amounts(shares).Should().Equal(new Dictionary<Guid, decimal> { [Alice] = 60m, [Bob] = 30m });
    }

    [Fact]
    public void Shares_EqualFractions_LeftoverGoesToTheLowestId()
    {
        var shares = Splitter.Split(100m, SplitOf(SplitMethod.Shares, (Carol, 1m), (Bob, 1m), (Alice, 1m)));

        shares.Select(s => s.UserId).Should().Equal(Alice, Bob, Carol);
        shares.Select(s => s.Amount).Should().Equal(33.34m, 33.33m, 33.33m);
    }

    [Fact]
    public void Shares_CurrencyWithoutCents_GivesWholeNumbers()
    {
        var shares = Splitter.Split(1000m, SplitOf(SplitMethod.Shares, (Alice, 1m), (Bob, 1m), (Carol, 1m)), decimalPlaces: 0);

        shares.Select(s => s.Amount).Should().Equal(334m, 333m, 333m);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.005")]
    [InlineData("1001")]
    public void Shares_InvalidNumberOfShares_Throws(string value)
    {
        var act = () => Splitter.Split(100m, SplitOf(SplitMethod.Shares, (Alice, Dec(value)), (Bob, 1m)));

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void NoParticipants_Throws()
    {
        var act = () => Splitter.Split(100m, new ExpenseSplit(SplitMethod.Equal, []));

        act.Should().Throw<DomainException>().WithMessage("*At least one participant*");
    }

    [Fact]
    public void SamePersonTwice_Throws()
    {
        var act = () => Splitter.Split(100m, SplitOf(SplitMethod.Shares, (Alice, 1m), (Alice, 2m)));

        act.Should().Throw<DomainException>().WithMessage("*only appear once*");
    }

    [Theory]
    [InlineData(SplitMethod.Equal)]
    [InlineData(SplitMethod.Percentage)]
    [InlineData(SplitMethod.Shares)]
    public void SharesAlwaysAddUpToTheTotal(SplitMethod method)
    {
        var split = SplitOf(method, (Alice, 13m), (Bob, 29m), (Carol, 58m));

        foreach (var amount in new[] { 0.01m, 0.07m, 1m, 99.99m, 123.45m, 1000000m })
        {
            Splitter.Split(amount, split).Sum(s => s.Amount).Should().Be(amount);
        }
    }
}
