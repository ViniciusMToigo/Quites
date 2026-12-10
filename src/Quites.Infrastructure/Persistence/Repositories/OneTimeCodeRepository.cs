using Microsoft.EntityFrameworkCore;
using Quites.Application.Abstractions.Persistence;
using Quites.Domain.Users;

namespace Quites.Infrastructure.Persistence.Repositories;

public sealed class OneTimeCodeRepository(QuitesDbContext db) : IOneTimeCodeRepository
{
    public Task<OneTimeCode?> GetLatestAsync(Guid userId, OneTimeCodePurpose purpose, CancellationToken cancellationToken) =>
        db.OneTimeCodes
            .Where(c => c.UserId == userId && c.Purpose == purpose)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    /// <summary>Marks them for removal; they are deleted with the caller's next SaveChanges.</summary>
    public async Task RemoveAllAsync(Guid userId, OneTimeCodePurpose purpose, CancellationToken cancellationToken)
    {
        var codes = await db.OneTimeCodes
            .Where(c => c.UserId == userId && c.Purpose == purpose)
            .ToListAsync(cancellationToken);
        db.OneTimeCodes.RemoveRange(codes);
    }

    public void Add(OneTimeCode code) => db.OneTimeCodes.Add(code);
}
