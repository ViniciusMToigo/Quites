using FluentValidation;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Common.Exceptions;
using Quites.Application.Groups;
using Quites.Domain.Settlements;

namespace Quites.Application.Settlements;

public sealed class SettlementService(
    ISettlementRepository settlements,
    IGroupRepository groups,
    IUnitOfWork unitOfWork,
    IValidator<SettlementRequest> validator) : ISettlementService
{
    public async Task<SettlementDto> CreateAsync(
        Guid currentUserId, Guid groupId, SettlementRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var group = await groups.GetForMemberAsync(groupId, currentUserId, cancellationToken);
        var settlement = Settlement.Create(group, request.FromUserId, request.ToUserId, request.Amount, request.Date);

        settlements.Add(settlement);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return SettlementDto.From(settlement);
    }

    public async Task<IReadOnlyList<SettlementDto>> ListAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken)
    {
        await groups.GetForMemberAsync(groupId, currentUserId, cancellationToken);

        var groupSettlements = await settlements.GetByGroupAsync(groupId, cancellationToken);
        return groupSettlements.Select(SettlementDto.From).ToList();
    }

    public async Task<SettlementDto> GetAsync(Guid currentUserId, Guid settlementId, CancellationToken cancellationToken) =>
        SettlementDto.From(await GetForMemberAsync(settlementId, currentUserId, cancellationToken));

    public async Task DeleteAsync(Guid currentUserId, Guid settlementId, CancellationToken cancellationToken)
    {
        var settlement = await GetForMemberAsync(settlementId, currentUserId, cancellationToken);
        settlements.Remove(settlement);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Outsiders get the same 404 for a payment that exists and one that doesn't.</summary>
    private async Task<Settlement> GetForMemberAsync(Guid settlementId, Guid userId, CancellationToken cancellationToken)
    {
        var settlement = await settlements.GetByIdAsync(settlementId, cancellationToken)
            ?? throw new NotFoundException("Payment", settlementId);

        var group = await groups.GetByIdAsync(settlement.GroupId, cancellationToken);
        if (group is null || !group.IsMember(userId))
        {
            throw new NotFoundException("Payment", settlementId);
        }

        return settlement;
    }
}
