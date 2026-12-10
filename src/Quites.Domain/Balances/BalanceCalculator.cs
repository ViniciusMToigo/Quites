using Quites.Domain.Expenses;
using Quites.Domain.Settlements;

namespace Quites.Domain.Balances;

/// <summary>Net balance of a member: positive means they are owed money, negative means they owe.</summary>
public sealed record MemberBalance(Guid UserId, decimal Amount);

public static class BalanceCalculator
{
    /// <summary>
    /// Computes each member's net balance (amount paid minus amount owed), ordered by user id.
    /// A settlement moves money from one member to another: the payer's balance goes up, the receiver's down.
    /// </summary>
    public static IReadOnlyList<MemberBalance> Calculate(
        IEnumerable<Guid> memberIds, IEnumerable<Expense> expenses, IEnumerable<Settlement>? settlements = null)
    {
        ArgumentNullException.ThrowIfNull(memberIds);
        ArgumentNullException.ThrowIfNull(expenses);

        // Every member appears, even with a zero balance.
        var balances = memberIds.Distinct().ToDictionary(id => id, _ => 0m);

        foreach (var expense in expenses)
        {
            balances[expense.PaidByUserId] = balances.GetValueOrDefault(expense.PaidByUserId) + expense.Amount;

            foreach (var share in expense.Shares)
            {
                balances[share.UserId] = balances.GetValueOrDefault(share.UserId) - share.Amount;
            }
        }

        foreach (var settlement in settlements ?? [])
        {
            balances[settlement.FromUserId] = balances.GetValueOrDefault(settlement.FromUserId) + settlement.Amount;
            balances[settlement.ToUserId] = balances.GetValueOrDefault(settlement.ToUserId) - settlement.Amount;
        }

        return balances
            .OrderBy(entry => entry.Key)
            .Select(entry => new MemberBalance(entry.Key, entry.Value))
            .ToList();
    }
}
