using FluentValidation.TestHelper;
using Quites.Application.Settlements;
using static Quites.Application.Tests.TestData;

namespace Quites.Application.Tests.Settlements;

public class SettlementRequestValidatorTests
{
    private readonly SettlementRequestValidator _validator = new();

    [Fact]
    public void ValidRequest_HasNoErrors()
    {
        _validator.TestValidate(new SettlementRequest(Bob.Id, Alice.Id, 30m, Today)).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void PayingYourself_HasError()
    {
        _validator.TestValidate(new SettlementRequest(Bob.Id, Bob.Id, 30m, Today))
            .ShouldHaveValidationErrorFor(r => r.ToUserId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10.005)]
    public void InvalidAmount_HasError(double amount)
    {
        _validator.TestValidate(new SettlementRequest(Bob.Id, Alice.Id, (decimal)amount, Today))
            .ShouldHaveValidationErrorFor(r => r.Amount);
    }
}
