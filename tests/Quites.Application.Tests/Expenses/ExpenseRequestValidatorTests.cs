using System.Globalization;
using FluentValidation.TestHelper;
using Quites.Application.Expenses;
using Quites.Domain.Expenses;

namespace Quites.Application.Tests.Expenses;

public class ExpenseRequestValidatorTests
{
    private readonly ExpenseRequestValidator _validator = new();

    private static ExpenseRequest ValidRequest() =>
        new("Dinner", 90m, new DateOnly(2026, 11, 4), Guid.NewGuid());

    [Fact]
    public void ValidRequest_HasNoErrors()
    {
        _validator.TestValidate(ValidRequest()).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void BlankDescription_HasError(string description)
    {
        _validator.TestValidate(ValidRequest() with { Description = description })
            .ShouldHaveValidationErrorFor(r => r.Description);
    }

    [Fact]
    public void DescriptionTooLong_HasError()
    {
        var request = ValidRequest() with { Description = new string('a', Expense.MaxDescriptionLength + 1) };

        _validator.TestValidate(request).ShouldHaveValidationErrorFor(r => r.Description);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("10.001")]
    public void InvalidAmount_HasError(string amount)
    {
        var request = ValidRequest() with { Amount = decimal.Parse(amount, CultureInfo.InvariantCulture) };

        _validator.TestValidate(request).ShouldHaveValidationErrorFor(r => r.Amount);
    }

    [Fact]
    public void MissingDate_HasError()
    {
        _validator.TestValidate(ValidRequest() with { Date = default })
            .ShouldHaveValidationErrorFor(r => r.Date);
    }

    [Fact]
    public void MissingPayer_HasError()
    {
        _validator.TestValidate(ValidRequest() with { PaidByUserId = Guid.Empty })
            .ShouldHaveValidationErrorFor(r => r.PaidByUserId);
    }

    [Fact]
    public void ValidSplit_HasNoErrors()
    {
        var request = ValidRequest() with
        {
            Split = new ExpenseSplitRequest(SplitMethod.Percentage,
                [new SplitPartRequest(Guid.NewGuid(), 40m), new SplitPartRequest(Guid.NewGuid(), 60m)]),
        };

        _validator.TestValidate(request).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void SplitWithoutParticipants_HasError()
    {
        var request = ValidRequest() with { Split = new ExpenseSplitRequest(SplitMethod.Equal, []) };

        _validator.TestValidate(request).ShouldHaveAnyValidationError();
    }

    [Fact]
    public void SplitWithTheSamePersonTwice_HasError()
    {
        var id = Guid.NewGuid();
        var request = ValidRequest() with
        {
            Split = new ExpenseSplitRequest(SplitMethod.Equal, [new SplitPartRequest(id), new SplitPartRequest(id)]),
        };

        _validator.TestValidate(request).ShouldHaveAnyValidationError();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    [InlineData("1.234")]
    public void SplitValueMissingOrInvalid_HasError(string? value)
    {
        var request = ValidRequest() with
        {
            Split = new ExpenseSplitRequest(SplitMethod.Shares,
                [new SplitPartRequest(Guid.NewGuid(), value is null ? null : decimal.Parse(value, CultureInfo.InvariantCulture))]),
        };

        _validator.TestValidate(request).ShouldHaveAnyValidationError();
    }

    [Fact]
    public void EqualSplit_DoesNotNeedValues()
    {
        var request = ValidRequest() with
        {
            Split = new ExpenseSplitRequest(SplitMethod.Equal, [new SplitPartRequest(Guid.NewGuid())]),
        };

        _validator.TestValidate(request).ShouldNotHaveAnyValidationErrors();
    }
}
