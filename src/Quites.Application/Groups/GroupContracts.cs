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

public sealed record AddMemberRequest(string Email);

public sealed record GroupSummaryDto(Guid Id, string Name, int MemberCount, string? Currency);

public sealed record GroupDto(Guid Id, string Name, Guid CreatedByUserId, IReadOnlyList<UserDto> Members, string? Currency);
