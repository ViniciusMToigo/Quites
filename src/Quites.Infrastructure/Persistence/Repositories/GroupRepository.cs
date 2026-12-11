using Microsoft.EntityFrameworkCore;
using Quites.Application.Abstractions.Persistence;
using Quites.Domain.Groups;

namespace Quites.Infrastructure.Persistence.Repositories;

/// <summary>
/// Groups are always loaded with their members, in the order they joined: the domain rules (IsMember,
/// AddMember, and who takes over when the manager leaves) need them.
/// </summary>
public sealed class GroupRepository(QuitesDbContext db) : IGroupRepository
{
    public Task<Group?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Groups
            .Include(g => g.Members.OrderBy(m => EF.Property<DateTimeOffset>(m, QuitesDbContext.CreatedAtColumn)))
            .FirstOrDefaultAsync(g => g.Id == id, cancellationToken);

    public Task<Group?> GetByInviteCodeAsync(string inviteCode, CancellationToken cancellationToken) =>
        db.Groups
            .Include(g => g.Members.OrderBy(m => EF.Property<DateTimeOffset>(m, QuitesDbContext.CreatedAtColumn)))
            .FirstOrDefaultAsync(g => g.InviteCode == inviteCode, cancellationToken);

    public async Task<IReadOnlyList<Group>> GetForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Groups
            .Include(g => g.Members.OrderBy(m => EF.Property<DateTimeOffset>(m, QuitesDbContext.CreatedAtColumn)))
            .Where(g => g.Members.Any(m => m.UserId == userId))
            .OrderBy(g => g.Name)
            .ToListAsync(cancellationToken);

    public void Add(Group group) => db.Groups.Add(group);

    public void Remove(Group group) => db.Groups.Remove(group);
}
