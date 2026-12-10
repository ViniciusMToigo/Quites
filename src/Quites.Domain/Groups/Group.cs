using Quites.Domain.Common;

namespace Quites.Domain.Groups;

public sealed class Group : Entity
{
    public const int MaxNameLength = 100;

    private readonly List<GroupMember> _members = [];

    private Group()
    {
    }

    public string Name { get; private set; } = string.Empty;

    public Guid CreatedByUserId { get; private set; }

    /// <summary>
    /// ISO 4217 code of the currency all the group's expenses are in. Null until the members choose it;
    /// expenses and payments can only be added once it is set.
    /// </summary>
    public string? Currency { get; private set; }

    public IReadOnlyCollection<GroupMember> Members => _members.AsReadOnly();

    /// <summary>Creates a group. The creator automatically becomes its first member.</summary>
    public static Group Create(string name, Guid createdByUserId, string? currency = null)
    {
        var group = new Group
        {
            Name = Guard.RequiredText(name, MaxNameLength, "group name"),
            CreatedByUserId = Guard.RequiredId(createdByUserId, "group creator"),
            Currency = currency is null ? null : Currencies.Required(currency),
        };

        group.AddMember(createdByUserId);
        return group;
    }

    public void Rename(string name) =>
        Name = Guard.RequiredText(name, MaxNameLength, "group name");

    /// <summary>
    /// Changes the currency. Callers must make sure the group has no expenses yet, or their amounts
    /// would silently change meaning (R$ 100 becoming US$ 100).
    /// </summary>
    public void ChangeCurrency(string currency) =>
        Currency = Currencies.Required(currency);

    public void AddMember(Guid userId)
    {
        Guard.RequiredId(userId, "member");

        if (IsMember(userId))
        {
            throw new DomainException("The user is already a member of this group.");
        }

        _members.Add(new GroupMember(Id, userId));
    }

    /// <summary>Decimal places of the group's currency. Throws if no currency was chosen yet.</summary>
    public int CurrencyDecimalPlaces() =>
        Currency is null
            ? throw new DomainException("Choose the group's currency before adding expenses or payments.")
            : Currencies.DecimalPlaces(Currency);

    public bool IsMember(Guid userId) =>
        _members.Exists(m => m.UserId == userId);
}
