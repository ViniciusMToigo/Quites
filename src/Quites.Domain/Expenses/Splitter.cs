using Quites.Domain.Common;

namespace Quites.Domain.Expenses;

/// <summary>Turns an <see cref="ExpenseSplit"/> into the amount each person owes.</summary>
public static class Splitter
{
    /// <summary>Most shares a single person can have, and most decimal places of a share or percentage.</summary>
    public const decimal MaxShares = 1000m;

    private const int ValueDecimalPlaces = 2;

    /// <summary>
    /// Splits <paramref name="amount"/> as <paramref name="split"/> says. The shares always add up to the
    /// exact amount, in the currency's smallest unit (cents, or whole units for currencies without cents).
    /// Shares are ordered by user id.
    /// </summary>
    public static IReadOnlyList<Share> Split(decimal amount, ExpenseSplit split, int decimalPlaces = 2)
    {
        ArgumentNullException.ThrowIfNull(split);
        ArgumentNullException.ThrowIfNull(split.Parts);
        Guard.ValidAmount(amount, decimalPlaces);

        var parts = split.Parts.OrderBy(p => p.UserId).ToList();
        if (parts.Count == 0)
        {
            throw new DomainException("At least one participant is required to split an expense.");
        }

        if (parts.Select(p => p.UserId).Distinct().Count() != parts.Count)
        {
            throw new DomainException("Each participant can only appear once in a split.");
        }

        return split.Method switch
        {
            SplitMethod.Equal => EqualSplitter.Split(amount, parts.Select(p => p.UserId), decimalPlaces),
            SplitMethod.Exact => Exact(amount, parts, decimalPlaces),
            SplitMethod.Percentage => Weighted(amount, Percentages(parts), decimalPlaces),
            SplitMethod.Shares => Weighted(amount, Shares(parts), decimalPlaces),
            _ => throw new DomainException("Unknown split method."),
        };
    }

    private static List<Share> Exact(decimal amount, List<SplitPart> parts, int decimalPlaces)
    {
        foreach (var part in parts)
        {
            Guard.ValidAmount(part.Value, decimalPlaces);
        }

        var sum = parts.Sum(p => p.Value);
        if (sum != amount)
        {
            throw new DomainException($"The amounts must add up to the expense total ({amount}), not {sum}.");
        }

        return parts.Select(p => new Share(p.UserId, p.Value)).ToList();
    }

    private static List<SplitPart> Percentages(List<SplitPart> parts)
    {
        foreach (var part in parts)
        {
            RequirePositive(part.Value, 100m, "percentage");
        }

        var sum = parts.Sum(p => p.Value);
        if (sum != 100m)
        {
            throw new DomainException($"The percentages must add up to 100, not {sum}.");
        }

        return parts;
    }

    private static List<SplitPart> Shares(List<SplitPart> parts)
    {
        foreach (var part in parts)
        {
            RequirePositive(part.Value, MaxShares, "number of shares");
        }

        return parts;
    }

    private static void RequirePositive(decimal value, decimal max, string what)
    {
        if (value <= 0m || value > max)
        {
            throw new DomainException($"Each {what} must be greater than zero and at most {max}.");
        }

        if (decimal.Round(value, ValueDecimalPlaces) != value)
        {
            throw new DomainException($"Each {what} can have at most {ValueDecimalPlaces} decimal places.");
        }
    }

    /// <summary>
    /// Proportional split by the largest remainder method: everyone gets the whole units of their exact
    /// part, then the units left over go to the largest fractions (ties to the lowest user id).
    /// </summary>
    private static List<Share> Weighted(decimal amount, List<SplitPart> parts, int decimalPlaces)
    {
        var unitsPerWhole = decimalPlaces == 0 ? 1m : 100m;
        var totalUnits = (long)(amount * unitsPerWhole);
        var totalWeight = parts.Sum(p => p.Value);

        var exact = parts.Select(p => totalUnits * p.Value / totalWeight).ToList();
        var units = exact.Select(e => (long)decimal.Floor(e)).ToArray();
        var leftover = totalUnits - units.Sum();

        var byLargestFraction = Enumerable.Range(0, parts.Count)
            .OrderByDescending(i => exact[i] - units[i])
            .ThenBy(i => i)
            .Take((int)leftover);
        foreach (var index in byLargestFraction)
        {
            units[index]++;
        }

        return parts.Select((p, i) => new Share(p.UserId, units[i] / unitsPerWhole)).ToList();
    }
}
