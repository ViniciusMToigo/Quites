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

    /// <summary>
    /// The member who manages the group: renames it, changes its currency, removes members and deletes it.
    /// Starts as its creator and can be handed over to another member.
    /// </summary>
    public Guid OwnerUserId { get; private set; }

    /// <summary>
    /// ISO 4217 code of the currency all the group's expenses are in. Null until the members choose it;
    /// expenses and payments can only be added once it is set.
    /// </summary>
    public string? Currency { get; private set; }

    public IReadOnlyCollection<GroupMember> Members => _members.AsReadOnly();

    /// <summary>Creates a group. The creator becomes its first member and its manager.</summary>
    public static Group Create(string name, Guid createdByUserId, string? currency = null)
    {
        var group = new Group
        {
            Name = Guard.RequiredText(name, MaxNameLength, "group name"),
            OwnerUserId = Guard.RequiredId(createdByUserId, "group creator"),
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

    /// <summary>
    /// Removes a member. If they managed the group, the member who joined first after them takes over.
    /// Removing the last member leaves the group empty (see <see cref="HasMembers"/>).
    /// </summary>
    public void RemoveMember(Guid userId)
    {
        var member = _members.Find(m => m.UserId == userId)
            ?? throw new DomainException("The user is not a member of this group.");

        _members.Remove(member);

        if (userId == OwnerUserId && _members.Count > 0)
        {
            OwnerUserId = _members[0].UserId;
        }
    }

    /// <summary>Hands the group over to another member.</summary>
    public void TransferOwnership(Guid newOwnerUserId)
    {
        if (!IsMember(newOwnerUserId))
        {
            throw new DomainException("The new manager must be a member of the group.");
        }

        OwnerUserId = newOwnerUserId;
    }

    public bool HasMembers => _members.Count > 0;

    /// <summary>Decimal places of the group's currency. Throws if no currency was chosen yet.</summary>
    public int CurrencyDecimalPlaces() =>
        Currency is null
            ? throw new DomainException("Choose the group's currency before adding expenses or payments.")
            : Currencies.DecimalPlaces(Currency);

    public bool IsMember(Guid userId) =>
        _members.Exists(m => m.UserId == userId);
}
