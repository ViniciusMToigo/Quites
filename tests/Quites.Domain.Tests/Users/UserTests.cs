using FluentAssertions;
using Quites.Domain.Common;
using Quites.Domain.Users;

namespace Quites.Domain.Tests.Users;

public class UserTests
{
    [Fact]
    public void Create_WithValidData_TrimsNameAndNormalizesEmail()
    {
        var user = User.Create("  Alice  ", "  Alice@Example.COM ", "hashed-password");

        user.Id.Should().NotBeEmpty();
        user.Name.Should().Be("Alice");
        user.Email.Should().Be("alice@example.com");
        user.PasswordHash.Should().Be("hashed-password");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankName_Throws(string name)
    {
        var act = () => User.Create(name, "alice@example.com", "hash");

        act.Should().Throw<DomainException>().WithMessage("*name*");
    }

    [Fact]
    public void Create_WithNameTooLong_Throws()
    {
        var name = new string('a', User.MaxNameLength + 1);

        var act = () => User.Create(name, "alice@example.com", "hash");

        act.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    [InlineData("@example.com")]
    [InlineData("alice@")]
    [InlineData("alice@@example.com")]
    [InlineData("alice smith@example.com")]
    public void Create_WithInvalidEmail_Throws(string email)
    {
        var act = () => User.Create("Alice", email, "hash");

        act.Should().Throw<DomainException>().WithMessage("*email*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithBlankPasswordHash_Throws(string passwordHash)
    {
        var act = () => User.Create("Alice", "alice@example.com", passwordHash);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_IsARealAccount()
    {
        User.Create("Alice", "alice@example.com", "hash").IsDemo.Should().BeFalse();
    }

    [Fact]
    public void CreateDemo_BelongsToItsDemoCopy()
    {
        var sandboxId = Guid.NewGuid();

        var user = User.CreateDemo("Alice", "alice.abc@demo.quites.dev", "hash", sandboxId);

        user.IsDemo.Should().BeTrue();
        user.DemoSandboxId.Should().Be(sandboxId);
    }

    [Fact]
    public void ChangePasswordHash_ReplacesIt()
    {
        var user = User.Create("Alice", "alice@example.com", "old");

        user.ChangePasswordHash("new");

        user.PasswordHash.Should().Be("new");
    }

    [Fact]
    public void Create_StartsWithAnUnconfirmedEmail_UntilConfirmed()
    {
        var user = User.Create("Alice", "alice@example.com", "hash");

        user.EmailConfirmed.Should().BeFalse();
        user.ConfirmEmail();
        user.EmailConfirmed.Should().BeTrue();
    }

    [Fact]
    public void CreateDemo_IsAlreadyConfirmed()
    {
        User.CreateDemo("Alice", "alice@demo.quites.dev", "hash", Guid.NewGuid()).EmailConfirmed.Should().BeTrue();
    }

    [Fact]
    public void CreateInvited_HasNoPasswordAndIsUnconfirmed()
    {
        var user = User.CreateInvited("Ghost", " Ghost@Example.com ");

        user.Email.Should().Be("ghost@example.com");
        user.IsInvited.Should().BeTrue();
        user.EmailConfirmed.Should().BeFalse();

        user.ChangePasswordHash("hash");
        user.IsInvited.Should().BeFalse();
    }

    [Fact]
    public void ChangePixKey_SetsAndRemovesTheKey()
    {
        var user = User.Create("Alice", "alice@example.com", "hash");

        user.ChangePixKey("+5511987654321");
        user.PixKey.Should().Be("+5511987654321");

        user.ChangePixKey(null);
        user.PixKey.Should().BeNull();
    }

    [Fact]
    public void ChangePixKey_WithAnInvalidKey_Throws()
    {
        var user = User.Create("Alice", "alice@example.com", "hash");

        var act = () => user.ChangePixKey("12345");

        act.Should().Throw<DomainException>().WithMessage("*Pix*");
    }

    [Fact]
    public void Delete_KeepsOnlyTheNameAndFreesTheEmail()
    {
        var user = User.Create("Alice", "alice@example.com", "hash");
        user.ChangePixKey("alice@example.com");

        user.Delete();

        user.IsDeleted.Should().BeTrue();
        user.Name.Should().Be("Alice");
        user.Email.Should().NotBe("alice@example.com").And.EndWith(".invalid");
        user.PasswordHash.Should().BeEmpty();
        user.PixKey.Should().BeNull();
        user.IsInvited.Should().BeFalse();
    }

    [Fact]
    public void Delete_ForADemoPerson_Throws()
    {
        var user = User.CreateDemo("Alice", "alice.abc@demo.quites.dev", "hash", Guid.NewGuid());

        var act = () => user.Delete();

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void ChangePhoto_ReturnsThePreviousOneToDelete()
    {
        var user = User.Create("Alice", "alice@example.com", "hash");

        user.ChangePhoto("photos/users/1.jpg").Should().BeNull();
        user.ChangePhoto("photos/users/2.jpg").Should().Be("photos/users/1.jpg");
        user.ChangePhoto(null).Should().Be("photos/users/2.jpg");
        user.PhotoKey.Should().BeNull();
    }
}
