using Quites.Application.Photos;
using Quites.Domain.Users;

namespace Quites.Application.Users;

/// <summary>
/// IsDemo: the user belongs to a demo copy, which is deleted when they log out.
/// EmailConfirmed: false for people invited to a group who haven't signed up (and confirmed) yet.
/// IsDeleted: the person deleted their account; only the name is left (and the e-mail is empty).
/// PixKey: only filled in for the user themselves (see <see cref="ForSelf"/>), never for other members.
/// PhotoId: changes with each new photo (the app adds it to the photo's address), null without one.
/// </summary>
public sealed record UserDto(
    Guid Id,
    string Name,
    string Email,
    bool IsDemo = false,
    bool EmailConfirmed = true,
    bool IsDeleted = false,
    string? PixKey = null,
    string? PhotoId = null)
{
    /// <summary>How other people see the user: no Pix key.</summary>
    public static UserDto From(User user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new UserDto(
            user.Id,
            user.Name,
            user.IsDeleted ? string.Empty : user.Email,
            user.IsDemo,
            user.EmailConfirmed,
            user.IsDeleted,
            PhotoId: PhotoService.PhotoIdOf(user.PhotoKey));
    }

    /// <summary>The user's own profile, with their Pix key.</summary>
    public static UserDto ForSelf(User user) => From(user) with { PixKey = user.PixKey };
}
