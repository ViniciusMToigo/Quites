using Microsoft.EntityFrameworkCore;
using Quites.Application.Abstractions.Persistence;
using Quites.Domain.Expenses;

namespace Quites.Infrastructure.Persistence.Repositories;

/// <summary>Expenses are always loaded with their shares, since balances and updates depend on them.</summary>
public sealed class ExpenseRepository(QuitesDbContext db) : IExpenseRepository
{
    public Task<Expense?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Expenses
            .Include(e => e.Shares)
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Expense>> GetByGroupAsync(Guid groupId, CancellationToken cancellationToken) =>
        await db.Expenses
            .Include(e => e.Shares)
            .Where(e => e.GroupId == groupId)
            .OrderByDescending(e => e.Date)
            .ToListAsync(cancellationToken);

    public Task<bool> AnyInGroupAsync(Guid groupId, CancellationToken cancellationToken) =>
        db.Expenses.AnyAsync(e => e.GroupId == groupId, cancellationToken);

    public void Add(Expense expense) => db.Expenses.Add(expense);

    public void Remove(Expense expense) => db.Expenses.Remove(expense);
}
