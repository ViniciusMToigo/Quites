using Quites.Application.Users;

namespace Quites.Application.Groups;

/// <summary>
/// Currency: ISO 4217 code, e.g. "BRL" or "USD" (see Currencies.Supported). Optional: it can be
/// chosen later, but expenses can only be added once it is set.
/// </summary>
public sealed record CreateGroupRequest(string Name, string? Currency = null);

/// <summary>
/// Currency: null keeps the current one. It can only change while the group has no expenses or payments.
/// </summary>
public sealed record UpdateGroupRequest(string Name, string? Currency = null);

/// <summary>
/// Name: only used when the e-mail has no account yet. The person is then invited: added with this name
/// (or the start of the e-mail) and sent an e-mail to sign up.
/// </summary>
public sealed record AddMemberRequest(string Email, string? Name = null);

/// <summary>The member who becomes the group's new manager.</summary>
public sealed record TransferOwnershipRequest(Guid UserId);

/// <summary>Code: the secret part of the invite link (the app builds the link as /join/{code}).</summary>
public sealed record InviteDto(string Code);

/// <summary>What the invite link shows before joining. AlreadyMember: the user is in the group already.</summary>
public sealed record InvitePreviewDto(Guid GroupId, string Name, int MemberCount, bool AlreadyMember);

/// <summary>PhotoId: changes with each new cover photo, null without one.</summary>
public sealed record GroupSummaryDto(Guid Id, string Name, int MemberCount, string? Currency, string? PhotoId = null);

/// <summary>OwnerUserId: the member who manages the group (see Group.OwnerUserId).</summary>
public sealed record GroupDto(
    Guid Id, string Name, Guid OwnerUserId, IReadOnlyList<UserDto> Members, string? Currency, string? PhotoId = null);
