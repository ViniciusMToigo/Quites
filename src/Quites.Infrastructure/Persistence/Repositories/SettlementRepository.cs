using Microsoft.EntityFrameworkCore;
using Quites.Application.Abstractions.Persistence;
using Quites.Domain.Settlements;

namespace Quites.Infrastructure.Persistence.Repositories;

public sealed class SettlementRepository(QuitesDbContext db) : ISettlementRepository
{
    public Task<Settlement?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Settlements.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Settlement>> GetByGroupAsync(Guid groupId, CancellationToken cancellationToken) =>
        await db.Settlements
            .Where(s => s.GroupId == groupId)
            .OrderByDescending(s => s.Date)
            .ThenByDescending(s => EF.Property<DateTimeOffset>(s, QuitesDbContext.CreatedAtColumn))
            .ToListAsync(cancellationToken);

    public Task<bool> AnyInGroupAsync(Guid groupId, CancellationToken cancellationToken) =>
        db.Settlements.AnyAsync(s => s.GroupId == groupId, cancellationToken);

    public void Add(Settlement settlement) => db.Settlements.Add(settlement);

    public void Remove(Settlement settlement) => db.Settlements.Remove(settlement);
}
