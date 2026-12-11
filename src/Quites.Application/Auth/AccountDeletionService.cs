using FluentValidation;
using Microsoft.Extensions.Logging;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Abstractions.Storage;
using Quites.Application.Expenses;
using Quites.Application.Abstractions.Security;
using Quites.Application.Common.Exceptions;
using Quites.Domain.Balances;
using Quites.Domain.Groups;
using Quites.Domain.Users;

namespace Quites.Application.Auth;

public interface IAccountDeletionService
{
    /// <summary>
    /// Deletes the user's account (see <see cref="User.Delete"/>). In each group: with a zero balance
    /// they leave it (the last member leaving deletes the group); with money still to settle they stay,
    /// as a deleted person, so the others' balances still add up. Either way, if they managed the group,
    /// the next member who joined (and still has an account) takes over.
    /// 400 wrong password, 403 demo person.
    /// </summary>
    Task DeleteAsync(Guid userId, DeleteAccountRequest request, CancellationToken cancellationToken);
}

public sealed class AccountDeletionService(
    IUserRepository users,
    IGroupRepository groups,
    IExpenseRepository expenses,
    ISettlementRepository settlements,
    IUnitOfWork unitOfWork,
    IPasswordHasher passwordHasher,
    IValidator<DeleteAccountRequest> validator,
    RefreshTokens refreshTokens,
    IFileStorage receipts,
    ILogger<AccountDeletionService> logger) : IAccountDeletionService
{
    public async Task DeleteAsync(Guid userId, DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await users.GetByIdAsync(userId, cancellationToken) ?? throw new NotFoundException("User", userId);
        if (user.IsDemo)
        {
            throw new ForbiddenException("Demo people are deleted when they log out.");
        }

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new ValidationException(
                [new FluentValidation.Results.ValidationFailure(nameof(request.Password), "The password is wrong.")]);
        }

        var orphanReceipts = new List<string>();
        foreach (var group in await groups.GetForUserAsync(userId, cancellationToken))
        {
            orphanReceipts.AddRange(await LeaveAsync(group, userId, cancellationToken));
        }

        if (user.PhotoKey is not null)
        {
            orphanReceipts.Add(user.PhotoKey);
        }

        user.Delete();
        await refreshTokens.RevokeAllAsync(user.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await ReceiptService.DeleteAllQuietlyAsync(receipts, logger, orphanReceipts, cancellationToken);
    }

    /// <summary>Returns the receipt files to delete, when the group was deleted (they were its last member).</summary>
    private async Task<IReadOnlyList<string>> LeaveAsync(Group group, Guid userId, CancellationToken cancellationToken)
    {
        var groupExpenses = await expenses.GetByGroupAsync(group.Id, cancellationToken);
        var groupSettlements = await settlements.GetByGroupAsync(group.Id, cancellationToken);
        var balance = BalanceCalculator.Calculate([userId], groupExpenses, groupSettlements)
            .Single(b => b.UserId == userId).Amount;

        if (balance == 0m)
        {
            group.RemoveMember(userId);
            if (!group.HasMembers)
            {
                groups.Remove(group);
                var files = groupExpenses.Where(e => e.ReceiptKey is not null).Select(e => e.ReceiptKey!).ToList();
                if (group.PhotoKey is not null)
                {
                    files.Add(group.PhotoKey);
                }

                return files;
            }
        }

        if (group.OwnerUserId != userId
            && !await IsDeletedAsync(group.OwnerUserId, cancellationToken))
        {
            return [];
        }

        // Members are in the order they joined: the first one who still has an account takes over.
        var others = group.Members.Select(m => m.UserId).Where(id => id != userId).ToList();
        var people = (await users.GetByIdsAsync(others, cancellationToken)).ToDictionary(u => u.Id);
        var successor = others.FirstOrDefault(id => people.TryGetValue(id, out var person) && !person.IsDeleted);
        if (successor != Guid.Empty)
        {
            group.TransferOwnership(successor);
        }

        return [];
    }

    private async Task<bool> IsDeletedAsync(Guid userId, CancellationToken cancellationToken) =>
        (await users.GetByIdAsync(userId, cancellationToken))?.IsDeleted ?? true;
}
