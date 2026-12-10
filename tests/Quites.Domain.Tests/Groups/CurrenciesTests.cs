using FluentAssertions;
using Quites.Domain.Common;
using Quites.Domain.Groups;

namespace Quites.Domain.Tests.Groups;

public class CurrenciesTests
{
    [Theory]
    [InlineData("BRL", 2)]
    [InlineData("USD", 2)]
    [InlineData("JPY", 0)]
    [InlineData("CLP", 0)]
    public void DecimalPlaces_FollowsIso4217(string code, int expected)
    {
        Currencies.DecimalPlaces(code).Should().Be(expected);
    }

    [Theory]
    [InlineData("brl", true)]
    [InlineData("EUR", true)]
    [InlineData("XYZ", false)]
    [InlineData(null, false)]
    public void IsSupported_IgnoresCase(string? code, bool expected)
    {
        Currencies.IsSupported(code).Should().Be(expected);
    }

    [Fact]
    public void DecimalPlaces_UnknownCurrency_Throws()
    {
        var act = () => Currencies.DecimalPlaces("XYZ");

        act.Should().Throw<DomainException>();
    }
}
