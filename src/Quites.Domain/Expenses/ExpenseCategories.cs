namespace Quites.Domain.Expenses;

/// <summary>
/// The kinds of expense the app knows (each has its own icon). An expense with no category is
/// categorized by the app from its description; one chosen by hand is stored.
/// </summary>
public static class ExpenseCategories
{
    public const int MaxLength = 20;

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        "groceries",
        "restaurants",
        "drinks",
        "transport",
        "fuel",
        "lodging",
        "travel",
        "housing",
        "utilities",
        "entertainment",
        "shopping",
        "health",
        "other",
    };

    public static bool IsValid(string? category) => category is not null && All.Contains(category);
}
