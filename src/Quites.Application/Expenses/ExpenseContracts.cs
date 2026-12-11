using Quites.Domain.Expenses;

namespace Quites.Application.Expenses;

/// <summary>
/// Used for both creating and updating an expense. Without <see cref="Split"/>, the expense is divided
/// equally among all current members of the group.
/// Category: one of ExpenseCategories.All, or null to let the app work it out from the description.
/// </summary>
public sealed record ExpenseRequest(
    string Description,
    decimal Amount,
    DateOnly Date,
    Guid PaidByUserId,
    ExpenseSplitRequest? Split = null,
    string? Category = null)
{
    public ExpenseSplit? ToSplit() =>
        Split is null
            ? null
            : new ExpenseSplit(
                Split.Method,
                Split.Participants.Select(p => new SplitPart(p.UserId, p.Value ?? 0m)).ToList());
}

/// <summary>Who takes part in the expense and how it is divided among them.</summary>
public sealed record ExpenseSplitRequest(SplitMethod Method, IReadOnlyList<SplitPartRequest> Participants);

/// <summary>
/// Value: the amount (Exact), the percentage (Percentage) or the number of shares (Shares).
/// Not used for an Equal split.
/// </summary>
public sealed record SplitPartRequest(Guid UserId, decimal? Value = null);

/// <summary>Value: what was entered for this person (see <see cref="SplitPartRequest"/>), null for Equal.</summary>
public sealed record ExpenseShareDto(Guid UserId, decimal Amount, decimal? Value);

/// <summary>
/// Category: chosen by hand, or null (the app works it out from the description).
/// ReceiptContentType: the attached receipt's media type, null without a receipt.
/// </summary>
public sealed record ExpenseDto(
    Guid Id,
    Guid GroupId,
    string Description,
    decimal Amount,
    DateOnly Date,
    Guid PaidByUserId,
    SplitMethod SplitMethod,
    IReadOnlyList<ExpenseShareDto> Shares,
    string? Category = null,
    string? ReceiptContentType = null)
{
    public static ExpenseDto From(Expense expense)
    {
        ArgumentNullException.ThrowIfNull(expense);

        return new ExpenseDto(
            expense.Id,
            expense.GroupId,
            expense.Description,
            expense.Amount,
            expense.Date,
            expense.PaidByUserId,
            expense.SplitMethod,
            expense.Shares
                .OrderBy(s => s.UserId)
                .Select(s => new ExpenseShareDto(s.UserId, s.Amount, s.Value))
                .ToList(),
            expense.Category,
            expense.ReceiptContentType);
    }
}
