using Quites.Domain.Common;
using Quites.Domain.Groups;

namespace Quites.Domain.Expenses;

public sealed class Expense : Entity
{
    public const int MaxDescriptionLength = 200;

    private readonly List<ExpenseShare> _shares = [];

    private Expense()
    {
    }

    public Guid GroupId { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public decimal Amount { get; private set; }

    public DateOnly Date { get; private set; }

    public Guid PaidByUserId { get; private set; }

    public SplitMethod SplitMethod { get; private set; }

    public IReadOnlyCollection<ExpenseShare> Shares => _shares.AsReadOnly();

    /// <summary>
    /// One of <see cref="ExpenseCategories.All"/> when chosen by hand; null lets the app work it out
    /// from the description.
    /// </summary>
    public string? Category { get; private set; }

    /// <summary>Where the photo or PDF of the receipt is stored, if one was attached.</summary>
    public string? ReceiptKey { get; private set; }

    /// <summary>The receipt's media type, e.g. "image/jpeg" or "application/pdf".</summary>
    public string? ReceiptContentType { get; private set; }

    public bool HasReceipt => ReceiptKey is not null;

    /// <summary>Sets the category, or null to let the app work it out from the description.</summary>
    public void Categorize(string? category)
    {
        if (category is not null && !ExpenseCategories.IsValid(category))
        {
            throw new DomainException("Unknown expense category.");
        }

        Category = category;
    }

    /// <summary>Attaches a receipt, replacing any previous one. Returns the replaced one's key, to delete it.</summary>
    public string? AttachReceipt(string key, string contentType)
    {
        var previous = ReceiptKey;
        ReceiptKey = Guard.RequiredText(key, 300, "receipt key");
        ReceiptContentType = Guard.RequiredText(contentType, 100, "receipt type");
        return previous;
    }

    /// <summary>Removes the receipt. Returns its key, to delete the file.</summary>
    public string? RemoveReceipt()
    {
        var previous = ReceiptKey;
        ReceiptKey = null;
        ReceiptContentType = null;
        return previous;
    }

    /// <summary>
    /// Creates an expense divided as <paramref name="split"/> says, or equally among all current members
    /// of the group when no split is given.
    /// </summary>
    public static Expense Create(
        Group group, string description, decimal amount, DateOnly date, Guid paidByUserId, ExpenseSplit? split = null)
    {
        ArgumentNullException.ThrowIfNull(group);

        var expense = new Expense { GroupId = group.Id };
        expense.Apply(group, description, amount, date, paidByUserId, split);
        return expense;
    }

    /// <summary>
    /// Updates the expense and divides it again, as <paramref name="split"/> says or equally among all
    /// current members of the group when no split is given.
    /// </summary>
    public void Update(
        Group group, string description, decimal amount, DateOnly date, Guid paidByUserId, ExpenseSplit? split = null)
    {
        ArgumentNullException.ThrowIfNull(group);

        if (group.Id != GroupId)
        {
            throw new DomainException("An expense cannot be moved to another group.");
        }

        Apply(group, description, amount, date, paidByUserId, split);
    }

    private void Apply(
        Group group, string description, decimal amount, DateOnly date, Guid paidByUserId, ExpenseSplit? split)
    {
        // Validate everything before mutating, so a failed update leaves the expense untouched.
        var validDescription = Guard.RequiredText(description, MaxDescriptionLength, "description");

        if (!group.IsMember(paidByUserId))
        {
            throw new DomainException("The payer must be a member of the group.");
        }

        split ??= ExpenseSplit.EqualAmong(group.Members.Select(m => m.UserId));
        if (split.Parts is not null && split.Parts.Any(p => !group.IsMember(p.UserId)))
        {
            throw new DomainException("Everyone in the split must be a member of the group.");
        }

        var newShares = Splitter.Split(amount, split, group.CurrencyDecimalPlaces());
        // What each person entered (amount, percentage or shares), kept so the split can be edited later.
        var values = split.Method == SplitMethod.Equal
            ? new Dictionary<Guid, decimal?>()
            : split.Parts!.ToDictionary(p => p.UserId, p => (decimal?)p.Value);

        Description = validDescription;
        Amount = amount;
        Date = date;
        PaidByUserId = paidByUserId;
        SplitMethod = split.Method;
        ReconcileShares(newShares, values);
    }

    /// <summary>
    /// Updates existing shares in place instead of clearing and re-adding them,
    /// so EF Core tracks them as updates rather than delete + insert of the same key.
    /// </summary>
    private void ReconcileShares(IReadOnlyList<Share> newShares, Dictionary<Guid, decimal?> values)
    {
        _shares.RemoveAll(existing => !newShares.Any(n => n.UserId == existing.UserId));

        foreach (var share in newShares)
        {
            var existing = _shares.Find(s => s.UserId == share.UserId);
            if (existing is null)
            {
                _shares.Add(new ExpenseShare(Id, share.UserId, share.Amount, values.GetValueOrDefault(share.UserId)));
            }
            else
            {
                existing.Change(share.Amount, values.GetValueOrDefault(share.UserId));
            }
        }
    }
}
