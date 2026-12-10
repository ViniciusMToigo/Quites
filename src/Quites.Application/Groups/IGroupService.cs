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

    /// <summary>Any member can add another registered user by e-mail.</summary>
    Task<GroupDto> AddMemberAsync(Guid currentUserId, Guid groupId, AddMemberRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Removes a member. Anyone can leave (their own id); only the manager can remove someone else.
    /// The person's balance must be zero: their debts are paid first. If the manager leaves, the member
    /// who joined first takes over, and a group left without members is deleted.
    /// </summary>
    Task RemoveMemberAsync(Guid currentUserId, Guid groupId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Only the manager can hand the group over to another member.</summary>
    Task<GroupDto> TransferOwnershipAsync(
        Guid currentUserId, Guid groupId, TransferOwnershipRequest request, CancellationToken cancellationToken);
}
