using FluentAssertions;
using Quites.Domain.Users;

namespace Quites.Domain.Tests.Users;

public class RefreshTokenTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void IsActive_UntilRevokedOrExpired()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), "hash", Now, TimeSpan.FromDays(60));

        token.IsActive(Now.AddDays(59)).Should().BeTrue();
        token.IsActive(Now.AddDays(60)).Should().BeFalse();

        token.Revoke(Now.AddMinutes(1));
        token.IsActive(Now.AddMinutes(2)).Should().BeFalse();
        token.RevokedAt.Should().Be(Now.AddMinutes(1));
    }

    [Fact]
    public void Revoke_KeepsTheFirstTime()
    {
        var token = RefreshToken.Create(Guid.NewGuid(), "hash", Now, TimeSpan.FromDays(60));

        token.Revoke(Now.AddMinutes(1));
        token.Revoke(Now.AddMinutes(5));

        token.RevokedAt.Should().Be(Now.AddMinutes(1));
    }
}
