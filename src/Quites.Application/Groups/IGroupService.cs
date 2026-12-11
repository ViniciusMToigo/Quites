namespace Quites.Application.Groups;

public interface IGroupService
{
    Task<GroupDto> CreateAsync(Guid currentUserId, CreateGroupRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<GroupSummaryDto>> ListMineAsync(Guid currentUserId, CancellationToken cancellationToken);

    Task<GroupDto> GetAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken);

    /// <summary>Only the group's manager can rename it or change its currency.</summary>
    Task<GroupDto> UpdateAsync(Guid currentUserId, Guid groupId, UpdateGroupRequest request, CancellationToken cancellationToken);

    /// <summary>Only the group's manager can delete it.</summary>
    Task DeleteAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken);

    /// <summary>
    /// Any member can add someone by e-mail. Without an account yet, the person is invited: added to the
    /// group as not confirmed, and e-mailed a link to sign up (in <paramref name="language"/>).
    /// </summary>
    Task<GroupDto> AddMemberAsync(
        Guid currentUserId, Guid groupId, AddMemberRequest request, string? language, CancellationToken cancellationToken);

    /// <summary>
    /// Removes a member. Anyone can leave (their own id); only the manager can remove someone else.
    /// The person's balance must be zero: their debts are paid first. If the manager leaves, the member
    /// who joined first takes over, and a group left without members is deleted.
    /// </summary>
    Task RemoveMemberAsync(Guid currentUserId, Guid groupId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Only the manager can hand the group over to another member.</summary>
    /// <summary>The group's invite code, created the first time it is asked for. Any member can share it.</summary>
    Task<InviteDto> GetInviteAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken);

    /// <summary>A new invite code, so links shared before stop working. Manager only.</summary>
    Task<InviteDto> ResetInviteAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken);

    /// <summary>The group behind an invite code (404 if no group has it).</summary>
    Task<InvitePreviewDto> PreviewInviteAsync(Guid currentUserId, string code, CancellationToken cancellationToken);

    /// <summary>Joins the group behind an invite code. Joining a group one is already in does nothing.</summary>
    Task<GroupDto> JoinAsync(Guid currentUserId, string code, CancellationToken cancellationToken);

    Task<GroupDto> TransferOwnershipAsync(
        Guid currentUserId, Guid groupId, TransferOwnershipRequest request, CancellationToken cancellationToken);
}
