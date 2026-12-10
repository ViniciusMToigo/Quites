using Quites.Domain.Settlements;

namespace Quites.Application.Abstractions.Persistence;

public interface ISettlementRepository
{
    Task<Settlement?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Returns all payments recorded in a group, newest first.</summary>
    Task<IReadOnlyList<Settlement>> GetByGroupAsync(Guid groupId, CancellationToken cancellationToken);

    /// <summary>Whether the group has at least one recorded payment.</summary>
    Task<bool> AnyInGroupAsync(Guid groupId, CancellationToken cancellationToken);

    void Add(Settlement settlement);

    void Remove(Settlement settlement);
}
