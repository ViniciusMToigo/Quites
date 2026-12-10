using FluentAssertions;
using Quites.Domain.Common;
using Quites.Domain.Users;

namespace Quites.Domain.Tests.Users;

public class OneTimeCodeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 12, 0, 0, TimeSpan.Zero);

    private static OneTimeCode NewCode() =>
        OneTimeCode.Create(Guid.NewGuid(), OneTimeCodePurpose.EmailVerification, "hash", Now, TimeSpan.FromMinutes(15));

    [Fact]
    public void IsUsable_UntilItExpires()
    {
        var code = NewCode();

        code.IsUsable(Now.AddMinutes(14)).Should().BeTrue();
        code.IsUsable(Now.AddMinutes(15)).Should().BeFalse();
    }

    [Fact]
    public void IsUsable_StopsAfterTooManyFailedAttempts()
    {
        var code = NewCode();

        for (var i = 0; i < OneTimeCode.MaxAttempts - 1; i++)
        {
            code.RegisterFailedAttempt();
        }
        code.IsUsable(Now).Should().BeTrue();

        code.RegisterFailedAttempt();
        code.IsUsable(Now).Should().BeFalse();
    }

    [Fact]
    public void Create_WithoutALifetime_Throws()
    {
        var act = () => OneTimeCode.Create(Guid.NewGuid(), OneTimeCodePurpose.PasswordReset, "hash", Now, TimeSpan.Zero);

        act.Should().Throw<DomainException>();
    }
}
