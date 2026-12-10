namespace Quites.Domain.Expenses;

/// <summary>The part of an expense owed by one member. Identified by (ExpenseId, UserId).</summary>
public sealed class ExpenseShare
{
    private ExpenseShare()
    {
    }

    internal ExpenseShare(Guid expenseId, Guid userId, decimal amount, decimal? value = null)
    {
        ExpenseId = expenseId;
        UserId = userId;
        Amount = amount;
        Value = value;
    }

    public Guid ExpenseId { get; private set; }

    public Guid UserId { get; private set; }

    public decimal Amount { get; private set; }

    /// <summary>
    /// What was entered for this person: the amount, percentage or number of shares, depending on the
    /// expense's <see cref="Expense.SplitMethod"/>. Null for an equal split.
    /// </summary>
    public decimal? Value { get; private set; }

    internal void Change(decimal amount, decimal? value)
    {
        Amount = amount;
        Value = value;
    }
}
