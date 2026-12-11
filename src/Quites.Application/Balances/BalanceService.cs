using Quites.Application.Abstractions.Persistence;
using Quites.Application.Groups;
using Quites.Domain.Balances;

namespace Quites.Application.Balances;

public sealed class BalanceService(
    IGroupRepository groups,
    IExpenseRepository expenses,
    ISettlementRepository settlements,
    IUserRepository users) : IBalanceService
{
    public async Task<GroupBalancesDto> GetAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken)
    {
        var group = await groups.GetForMemberAsync(groupId, currentUserId, cancellationToken);
        var groupExpenses = await expenses.GetByGroupAsync(groupId, cancellationToken);
        var groupSettlements = await settlements.GetByGroupAsync(groupId, cancellationToken);

        // The math lives in the domain; this service only loads data and adds names for display.
        // People who left the group still appear in old expenses. They only show up here if they
        // somehow still have money to settle (they can only leave with a zero balance).
        var balances = BalanceCalculator.Calculate(group.Members.Select(m => m.UserId), groupExpenses, groupSettlements)
            .Where(b => group.IsMember(b.UserId) || b.Amount != 0m)
            .ToList();
        var transfers = DebtSimplifier.Simplify(balances);

        var people = await users.GetByIdsAsync(balances.Select(b => b.UserId), cancellationToken);
        var byId = people.ToDictionary(u => u.Id);
        string NameOf(Guid userId) => byId.TryGetValue(userId, out var user) ? user.Name : "Unknown user";

        // Pix keys are only shown to whoever has to pay that person, and Pix only moves reais.
        string? PixKeyFor(Guid fromUserId, Guid toUserId) =>
            fromUserId == currentUserId && group.Currency == "BRL" && byId.TryGetValue(toUserId, out var user)
                ? user.PixKey
                : null;

        return new GroupBalancesDto(
            group.Id,
            balances.Select(b => new MemberBalanceDto(b.UserId, NameOf(b.UserId), b.Amount)).ToList(),
            transfers.Select(t => new TransferDto(
                t.FromUserId, NameOf(t.FromUserId), t.ToUserId, NameOf(t.ToUserId), t.Amount, PixKeyFor(t.FromUserId, t.ToUserId)))
                .ToList());
    }
}
