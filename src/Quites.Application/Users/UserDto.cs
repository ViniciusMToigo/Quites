using Quites.Domain.Users;

namespace Quites.Application.Users;

/// <summary>IsDemo: the user belongs to a demo copy, which is deleted when they log out.</summary>
public sealed record UserDto(Guid Id, string Name, string Email, bool IsDemo = false)
{
    public static UserDto From(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new UserDto(user.Id, user.Name, user.Email, user.IsDemo);
    }
}
