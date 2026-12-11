using Microsoft.Extensions.Logging;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Abstractions.Storage;
using Quites.Application.Common.Exceptions;
using Quites.Application.Groups;
using Quites.Domain.Expenses;

namespace Quites.Application.Expenses;

/// <summary>An open receipt file and its media type.</summary>
public sealed record ReceiptFile(Stream Content, string ContentType);

public interface IReceiptService
{
    /// <summary>
    /// Attaches a receipt (JPEG, PNG, WebP or PDF, up to <see cref="ReceiptService.MaxBytes"/>) to an
    /// expense, replacing any previous one. Any member can. 400 wrong type or too big, 403 demo,
    /// 404 not a member, 503 storage not configured.
    /// </summary>
    Task<ExpenseDto> AttachAsync(
        Guid currentUserId, Guid expenseId, Stream content, string contentType, long length, CancellationToken cancellationToken);

    /// <summary>The expense's receipt (404 if it has none).</summary>
    Task<ReceiptFile> GetAsync(Guid currentUserId, Guid expenseId, CancellationToken cancellationToken);

    Task<ExpenseDto> RemoveAsync(Guid currentUserId, Guid expenseId, CancellationToken cancellationToken);
}

public sealed class ReceiptService(
    IExpenseRepository expenses,
    IGroupRepository groups,
    IUserRepository users,
    IUnitOfWork unitOfWork,
    IFileStorage storage,
    ILogger<ReceiptService> logger) : IReceiptService
{
    /// <summary>Photos are shrunk by the app before upload, so 5 MB is plenty (and caps storage use).</summary>
    public const long MaxBytes = 5 * 1024 * 1024;

    private static readonly Dictionary<string, string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = "jpg",
        ["image/png"] = "png",
        ["image/webp"] = "webp",
        ["application/pdf"] = "pdf",
    };

    public async Task<ExpenseDto> AttachAsync(
        Guid currentUserId, Guid expenseId, Stream content, string contentType, long length, CancellationToken cancellationToken)
    {
        if (!Extensions.TryGetValue(contentType, out var extension))
        {
            throw new Domain.Common.DomainException("A receipt must be a photo (JPEG, PNG, WebP) or a PDF.");
        }

        if (length <= 0 || length > MaxBytes)
        {
            throw new Domain.Common.DomainException("A receipt can be at most 5 MB.");
        }

        var expense = await GetForMemberAsync(expenseId, currentUserId, cancellationToken);

        // Demo copies are deleted straight from the database, which would leave their files behind.
        var me = await users.GetByIdAsync(currentUserId, cancellationToken);
        if (me?.IsDemo == true)
        {
            throw new ForbiddenException("Receipts can't be attached in the demo.");
        }

        if (!storage.IsAvailable)
        {
            throw new StorageUnavailableException("Receipt storage is not configured.");
        }

        var key = $"receipts/{expense.GroupId:N}/{expense.Id:N}/{Guid.NewGuid():N}.{extension}";
        await storage.SaveAsync(key, content, contentType.ToLowerInvariant(), cancellationToken);

        var previous = expense.AttachReceipt(key, contentType.ToLowerInvariant());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await DeleteQuietlyAsync(storage, logger, previous, cancellationToken);

        return ExpenseDto.From(expense);
    }

    public async Task<ReceiptFile> GetAsync(Guid currentUserId, Guid expenseId, CancellationToken cancellationToken)
    {
        var expense = await GetForMemberAsync(expenseId, currentUserId, cancellationToken);
        if (expense.ReceiptKey is null || !storage.IsAvailable)
        {
            throw new NotFoundException("Receipt", expenseId);
        }

        var content = await storage.OpenAsync(expense.ReceiptKey, cancellationToken)
            ?? throw new NotFoundException("Receipt", expenseId);
        return new ReceiptFile(content, expense.ReceiptContentType!);
    }

    public async Task<ExpenseDto> RemoveAsync(Guid currentUserId, Guid expenseId, CancellationToken cancellationToken)
    {
        var expense = await GetForMemberAsync(expenseId, currentUserId, cancellationToken);

        var previous = expense.RemoveReceipt();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await DeleteQuietlyAsync(storage, logger, previous, cancellationToken);

        return ExpenseDto.From(expense);
    }

    /// <summary>
    /// Deletes a receipt file after its expense no longer points to it. Best effort: a file left
    /// behind costs a little storage, never wrong data.
    /// </summary>
    internal static async Task DeleteQuietlyAsync(
        IFileStorage storage, ILogger logger, string? key, CancellationToken cancellationToken)
    {
        // Demo pictures are shared by every demo copy (see DemoAssets in Infrastructure): never deleted.
        if (key is null || !storage.IsAvailable || key.StartsWith("demo/", StringComparison.Ordinal))
        {
            return;
        }

        try
        {
            await storage.DeleteAsync(key, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Could not delete receipt {Key}", key);
        }
    }

    /// <summary>The receipt files of a group's expenses, read before the group is deleted.</summary>
    internal static async Task<IReadOnlyList<string>> ReceiptKeysOfGroupAsync(
        IExpenseRepository expenses, Guid groupId, CancellationToken cancellationToken) =>
        (await expenses.GetByGroupAsync(groupId, cancellationToken))
            .Where(e => e.ReceiptKey is not null)
            .Select(e => e.ReceiptKey!)
            .ToList();

    /// <summary>Deletes receipt files of a deleted group (best effort, see <see cref="DeleteQuietlyAsync"/>).</summary>
    internal static async Task DeleteAllQuietlyAsync(
        IFileStorage storage, ILogger logger, IEnumerable<string> keys, CancellationToken cancellationToken)
    {
        foreach (var key in keys)
        {
            await DeleteQuietlyAsync(storage, logger, key, cancellationToken);
        }
    }

    private async Task<Expense> GetForMemberAsync(Guid expenseId, Guid userId, CancellationToken cancellationToken)
    {
        var expense = await expenses.GetByIdAsync(expenseId, cancellationToken)
            ?? throw new NotFoundException("Expense", expenseId);
        await groups.GetForMemberAsync(expense.GroupId, userId, cancellationToken);
        return expense;
    }
}
