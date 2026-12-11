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

    /// <summary>Where the cover photo is stored (see the file storage), or null without one.</summary>
    public string? PhotoKey { get; private set; }

    /// <summary>Sets (or removes, with null) the cover photo. Returns the replaced one's key, to delete the file.</summary>
    public string? ChangePhoto(string? key)
    {
        var previous = PhotoKey;
        PhotoKey = key is null ? null : Guard.RequiredText(key, 300, "photo key");
        return previous;
    }

    public const int InviteCodeLength = 22;

    /// <summary>
    /// The secret part of the group's invite link: whoever opens the link (and has an account) joins.
    /// Null until a member first shares the link; changing it makes the old link stop working.
    /// </summary>
    public string? InviteCode { get; private set; }

    /// <summary>Sets a new invite code (random, made by the caller), so older links stop working.</summary>
    public void ChangeInviteCode(string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length != InviteCodeLength)
        {
            throw new DomainException("An invite code must be 22 characters long.");
        }

        InviteCode = code;
    }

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
