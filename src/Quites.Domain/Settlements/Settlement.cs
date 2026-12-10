using Quites.Domain.Common;
using Quites.Domain.Groups;

namespace Quites.Domain.Settlements;

/// <summary>
/// A payment between two members to settle up, e.g. "Bob paid Alice R$ 30". It isn't an expense:
/// nobody consumed anything, money only moved, so it shifts the two balances and nothing else.
/// </summary>
public sealed class Settlement : Entity
{
    private Settlement()
    {
    }

    public Guid GroupId { get; private set; }

    /// <summary>Who paid (the member who owed).</summary>
    public Guid FromUserId { get; private set; }

    /// <summary>Who received the money.</summary>
    public Guid ToUserId { get; private set; }

    /// <summary>In the group's currency.</summary>
    public decimal Amount { get; private set; }

    public DateOnly Date { get; private set; }

    public static Settlement Create(Group group, Guid fromUserId, Guid toUserId, decimal amount, DateOnly date)
    {
        ArgumentNullException.ThrowIfNull(group);

        if (!group.IsMember(fromUserId) || !group.IsMember(toUserId))
        {
            throw new DomainException("Both people in a payment must be members of the group.");
        }

        if (fromUserId == toUserId)
        {
            throw new DomainException("A member can't pay themselves.");
        }

        return new Settlement
        {
            GroupId = group.Id,
            FromUserId = fromUserId,
            ToUserId = toUserId,
            Amount = Guard.ValidAmount(amount, group.CurrencyDecimalPlaces()),
            Date = date,
        };
    }
}
