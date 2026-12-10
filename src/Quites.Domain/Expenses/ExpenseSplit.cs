namespace Quites.Domain.Expenses;

/// <summary>
/// One person taking part in a split. <see cref="Value"/> depends on the method: ignored for
/// <see cref="SplitMethod.Equal"/>, the amount for <see cref="SplitMethod.Exact"/>, the percentage for
/// <see cref="SplitMethod.Percentage"/> and the number of shares for <see cref="SplitMethod.Shares"/>.
/// </summary>
public sealed record SplitPart(Guid UserId, decimal Value = 0m);

/// <summary>Who takes part in an expense and how it is divided among them.</summary>
public sealed record ExpenseSplit(SplitMethod Method, IReadOnlyList<SplitPart> Parts)
{
    /// <summary>The same amount for each of the given people.</summary>
    public static ExpenseSplit EqualAmong(IEnumerable<Guid> userIds) =>
        new(SplitMethod.Equal, userIds.Select(id => new SplitPart(id)).ToList());
}
