using FluentValidation;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Common.Exceptions;
using Quites.Application.Groups;
using Quites.Domain.Balances;
using Quites.Domain.Settlements;

namespace Quites.Application.Settlements;

public sealed class SettlementService(
    ISettlementRepository settlements,
    IGroupRepository groups,
    IExpenseRepository expenses,
    IUnitOfWork unitOfWork,
    IValidator<SettlementRequest> validator) : ISettlementService
{
    public async Task<SettlementDto> CreateAsync(
        Guid currentUserId, Guid groupId, SettlementRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var group = await groups.GetForMemberAsync(groupId, currentUserId, cancellationToken);
        var settlement = Settlement.Create(group, request.FromUserId, request.ToUserId, request.Amount, request.Date);
        await EnsureItSettlesADebtAsync(group.Id, settlement, cancellationToken);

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

    /// <summary>
    /// A payment pays off a debt: the payer must owe money in the group, the receiver must be owed money,
    /// and it can't be more than either of those, or it would create a new debt the other way.
    /// </summary>
    private async Task EnsureItSettlesADebtAsync(Guid groupId, Settlement settlement, CancellationToken cancellationToken)
    {
        var groupExpenses = await expenses.GetByGroupAsync(groupId, cancellationToken);
        var groupSettlements = await settlements.GetByGroupAsync(groupId, cancellationToken);
        var balances = BalanceCalculator
            .Calculate([settlement.FromUserId, settlement.ToUserId], groupExpenses, groupSettlements)
            .ToDictionary(b => b.UserId, b => b.Amount);

        var owes = -balances[settlement.FromUserId];
        var owed = balances[settlement.ToUserId];
        if (owes <= 0m)
        {
            throw new ConflictException("The payer doesn't owe anything in this group.");
        }

        if (owed <= 0m)
        {
            throw new ConflictException("The receiver isn't owed anything in this group.");
        }

        var most = Math.Min(owes, owed);
        if (settlement.Amount > most)
        {
            throw new ConflictException($"The payment can be at most {most}, what is still owed.");
        }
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
