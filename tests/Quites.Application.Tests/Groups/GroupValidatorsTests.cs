using FluentValidation.TestHelper;
using Quites.Application.Groups;
using Quites.Domain.Groups;

namespace Quites.Application.Tests.Groups;

public class GroupValidatorsTests
{
    [Fact]
    public void CreateGroup_ValidName_HasNoErrors()
    {
        new CreateGroupRequestValidator().TestValidate(new CreateGroupRequest("House", "BRL"))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CreateGroup_BlankName_HasError(string name)
    {
        new CreateGroupRequestValidator().TestValidate(new CreateGroupRequest(name, "BRL"))
            .ShouldHaveValidationErrorFor(r => r.Name);
    }

    [Fact]
    public void CreateGroup_NameTooLong_HasError()
    {
        var request = new CreateGroupRequest(new string('a', Group.MaxNameLength + 1), "BRL");

        new CreateGroupRequestValidator().TestValidate(request).ShouldHaveValidationErrorFor(r => r.Name);
    }

    [Fact]
    public void UpdateGroup_BlankName_HasError()
    {
        new UpdateGroupRequestValidator().TestValidate(new UpdateGroupRequest("", "BRL"))
            .ShouldHaveValidationErrorFor(r => r.Name);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void AddMember_InvalidEmail_HasError(string email)
    {
        new AddMemberRequestValidator().TestValidate(new AddMemberRequest(email))
            .ShouldHaveValidationErrorFor(r => r.Email);
    }

    [Theory]
    [InlineData("")]
    [InlineData("XYZ")]
    public void CreateGroup_UnsupportedCurrency_HasError(string currency)
    {
        new CreateGroupRequestValidator().TestValidate(new CreateGroupRequest("House", currency))
            .ShouldHaveValidationErrorFor(r => r.Currency);
    }

    [Fact]
    public void UpdateGroup_UnsupportedCurrency_HasError()
    {
        new UpdateGroupRequestValidator().TestValidate(new UpdateGroupRequest("House", "XYZ"))
            .ShouldHaveValidationErrorFor(r => r.Currency);
    }
}
