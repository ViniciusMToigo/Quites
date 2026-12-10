namespace Quites.Application.Settlements;

public interface ISettlementService
{
    /// <summary>
    /// Records a payment between two members of the group. Any member can do this. The payer must owe
    /// money, the receiver must be owed money, and the amount can't be more than either (409 otherwise).
    /// </summary>
    Task<SettlementDto> CreateAsync(Guid currentUserId, Guid groupId, SettlementRequest request, CancellationToken cancellationToken);

    /// <summary>Lists the group's payments, newest first. Members only.</summary>
    Task<IReadOnlyList<SettlementDto>> ListAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken);

    Task<SettlementDto> GetAsync(Guid currentUserId, Guid settlementId, CancellationToken cancellationToken);

    /// <summary>Removes a payment recorded by mistake. Any member of the group can do this.</summary>
    Task DeleteAsync(Guid currentUserId, Guid settlementId, CancellationToken cancellationToken);
}
