using Quites.Domain.Groups;

namespace Quites.Application.Abstractions.Persistence;

public interface IGroupRepository
{
    /// <summary>Returns the group with its members loaded, or null.</summary>
    Task<Group?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Returns every group the user is a member of, with members loaded.</summary>
    Task<IReadOnlyList<Group>> GetForUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>The group whose invite link has this code, with its members, or null.</summary>
    Task<Group?> GetByInviteCodeAsync(string inviteCode, CancellationToken cancellationToken);

    void Add(Group group);

    void Remove(Group group);
}
