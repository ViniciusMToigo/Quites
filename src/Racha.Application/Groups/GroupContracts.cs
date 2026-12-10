using Racha.Application.Users;

namespace Racha.Application.Groups;

/// <summary>Currency: ISO 4217 code, e.g. "BRL" or "USD" (see Currencies.Supported).</summary>
public sealed record CreateGroupRequest(string Name, string Currency);

/// <summary>The currency can only change while the group has no expenses.</summary>
public sealed record UpdateGroupRequest(string Name, string Currency);

public sealed record AddMemberRequest(string Email);

public sealed record GroupSummaryDto(Guid Id, string Name, int MemberCount, string Currency);

public sealed record GroupDto(Guid Id, string Name, Guid CreatedByUserId, IReadOnlyList<UserDto> Members, string Currency);
