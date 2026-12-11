using FluentAssertions;
using Quites.Domain.Users;

namespace Quites.Domain.Tests.Users;

public class PixKeysTests
{
    [Theory]
    [InlineData("52998224725")] // CPF
    [InlineData("11222333000181")] // CNPJ
    [InlineData("+5511987654321")] // mobile
    [InlineData("+551133334444")] // landline
    [InlineData("alice@example.com")]
    [InlineData("123e4567-e89b-12d3-a456-426614174000")] // random key
    public void IsValid_AcceptsEachKindOfKey(string key) =>
        PixKeys.IsValid(key).Should().BeTrue();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("52998224726")] // wrong CPF check digit
    [InlineData("11111111111")] // repeated digits
    [InlineData("11222333000182")] // wrong CNPJ check digit
    [InlineData("529.982.247-25")] // not normalized
    [InlineData("11987654321")] // phone without +55 (would be read as a CPF)
    [InlineData("+15551234567")] // not a Brazilian phone
    [InlineData("Alice@Example.com")] // e-mail not in lower case
    [InlineData("123E4567-E89B-12D3-A456-426614174000")] // random key not in lower case
    [InlineData("not a key")]
    public void IsValid_RejectsAnythingElse(string? key) =>
        PixKeys.IsValid(key).Should().BeFalse();

    [Fact]
    public void IsValid_RejectsKeysLongerThanThePixLimit()
    {
        var email = new string('a', PixKeys.MaxLength - "@example.com".Length + 1) + "@example.com";

        PixKeys.IsValid(email).Should().BeFalse();
    }
}
