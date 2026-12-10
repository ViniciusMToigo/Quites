using Quites.Domain.Common;

namespace Quites.Domain.Expenses;

public sealed record Share(Guid UserId, decimal Amount);

/// <summary>Splits an amount equally, distributing leftover cents (or units) deterministically.</summary>
public static class EqualSplitter
{
    /// <summary>
    /// Splits <paramref name="amount"/> among the participants. Shares always add up to the exact amount;
    /// leftover cents go one each to the participants with the lowest ids. For a currency without cents
    /// (<paramref name="decimalPlaces"/> = 0) the shares are whole numbers and leftover units go the same way.
    /// </summary>
    public static IReadOnlyList<Share> Split(decimal amount, IEnumerable<Guid> participantIds, int decimalPlaces = 2)
    {
        ArgumentNullException.ThrowIfNull(participantIds);
        Guard.ValidAmount(amount, decimalPlaces);

        var participants = participantIds.Order().ToList();
        if (participants.Count == 0)
        {
            throw new DomainException("At least one participant is required to split an expense.");
        }

        if (participants.Distinct().Count() != participants.Count)
        {
            throw new DomainException("Each participant can only appear once in a split.");
        }

        // Work in the smallest unit (cents, or whole units) to avoid any rounding drift.
        var unitsPerWhole = decimalPlaces == 0 ? 1m : 100m;
        var totalUnits = (long)(amount * unitsPerWhole);
        var baseUnits = totalUnits / participants.Count;
        var leftoverUnits = totalUnits % participants.Count;

        return participants
            .Select((userId, index) =>
                new Share(userId, (baseUnits + (index < leftoverUnits ? 1 : 0)) / unitsPerWhole))
            .ToList();
    }
}
