using Microsoft.Extensions.Logging;
using Quites.Application.Abstractions.Persistence;
using Quites.Application.Abstractions.Storage;
using Quites.Application.Common.Exceptions;
using Quites.Application.Expenses;
using Quites.Application.Groups;
using Quites.Application.Users;
using Quites.Domain.Common;
using Quites.Domain.Users;

namespace Quites.Application.Photos;

/// <summary>An open photo file and its media type.</summary>
public sealed record PhotoFile(Stream Content, string ContentType);

/// <summary>
/// Profile photos and group cover photos. Uploads: JPEG, PNG or WebP up to <see cref="PhotoService.MaxBytes"/>
/// (the app shrinks them first); 400 otherwise, 403 in the demo, 503 without storage.
/// </summary>
public interface IPhotoService
{
    Task<UserDto> SetMyPhotoAsync(
        Guid currentUserId, Stream content, string contentType, long length, CancellationToken cancellationToken);

    Task<UserDto> RemoveMyPhotoAsync(Guid currentUserId, CancellationToken cancellationToken);

    /// <summary>Someone's photo, seen by themselves or by people they share a group with (404 otherwise).</summary>
    Task<PhotoFile> GetUserPhotoAsync(Guid currentUserId, Guid userId, CancellationToken cancellationToken);

    /// <summary>Sets the group's cover photo. Manager only (403).</summary>
    Task SetGroupPhotoAsync(
        Guid currentUserId, Guid groupId, Stream content, string contentType, long length, CancellationToken cancellationToken);

    Task RemoveGroupPhotoAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken);

    /// <summary>The group's cover photo, for its members.</summary>
    Task<PhotoFile> GetGroupPhotoAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken);
}

public sealed class PhotoService(
    IUserRepository users,
    IGroupRepository groups,
    IUnitOfWork unitOfWork,
    IFileStorage storage,
    ILogger<PhotoService> logger) : IPhotoService
{
    /// <summary>The app sends photos already shrunk; this only caps what a direct API call can store.</summary>
    public const long MaxBytes = 2 * 1024 * 1024;

    private static readonly Dictionary<string, string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = "jpg",
        ["image/png"] = "png",
        ["image/webp"] = "webp",
    };

    /// <summary>
    /// The part of a photo's key that changes with each upload ("photos/users/{id}/{photoId}.jpg"): the app
    /// adds it to the photo's address, so a new photo isn't hidden by the old one in the browser cache.
    /// </summary>
    public static string? PhotoIdOf(string? key) => key is null ? null : Path.GetFileNameWithoutExtension(key);

    public async Task<UserDto> SetMyPhotoAsync(
        Guid currentUserId, Stream content, string contentType, long length, CancellationToken cancellationToken)
    {
        var extension = CheckFile(contentType, length);
        var me = await users.GetByIdAsync(currentUserId, cancellationToken)
            ?? throw new NotFoundException("User", currentUserId);
        CheckCanUpload(me);

        var key = await SaveAsync($"photos/users/{me.Id:N}", extension, content, contentType, cancellationToken);
        var previous = me.ChangePhoto(key);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await ReceiptService.DeleteQuietlyAsync(storage, logger, previous, cancellationToken);

        return UserDto.ForSelf(me);
    }

    public async Task<UserDto> RemoveMyPhotoAsync(Guid currentUserId, CancellationToken cancellationToken)
    {
        var me = await users.GetByIdAsync(currentUserId, cancellationToken)
            ?? throw new NotFoundException("User", currentUserId);

        var previous = me.ChangePhoto(null);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await ReceiptService.DeleteQuietlyAsync(storage, logger, previous, cancellationToken);

        return UserDto.ForSelf(me);
    }

    public async Task<PhotoFile> GetUserPhotoAsync(Guid currentUserId, Guid userId, CancellationToken cancellationToken)
    {
        if (userId != currentUserId
            && !(await groups.GetForUserAsync(currentUserId, cancellationToken)).Any(g => g.IsMember(userId)))
        {
            throw new NotFoundException("Photo", userId);
        }

        var user = await users.GetByIdAsync(userId, cancellationToken);
        return await OpenAsync(user?.PhotoKey, userId, cancellationToken);
    }

    public async Task SetGroupPhotoAsync(
        Guid currentUserId, Guid groupId, Stream content, string contentType, long length, CancellationToken cancellationToken)
    {
        var extension = CheckFile(contentType, length);
        var group = await GetForManagerAsync(groupId, currentUserId, cancellationToken);
        var me = await users.GetByIdAsync(currentUserId, cancellationToken);
        CheckCanUpload(me!);

        var key = await SaveAsync($"photos/groups/{group.Id:N}", extension, content, contentType, cancellationToken);
        var previous = group.ChangePhoto(key);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await ReceiptService.DeleteQuietlyAsync(storage, logger, previous, cancellationToken);
    }

    public async Task RemoveGroupPhotoAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken)
    {
        var group = await GetForManagerAsync(groupId, currentUserId, cancellationToken);

        var previous = group.ChangePhoto(null);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await ReceiptService.DeleteQuietlyAsync(storage, logger, previous, cancellationToken);
    }

    public async Task<PhotoFile> GetGroupPhotoAsync(Guid currentUserId, Guid groupId, CancellationToken cancellationToken)
    {
        var group = await groups.GetForMemberAsync(groupId, currentUserId, cancellationToken);
        return await OpenAsync(group.PhotoKey, groupId, cancellationToken);
    }

    private static string CheckFile(string contentType, long length)
    {
        if (!Extensions.TryGetValue(contentType, out var extension))
        {
            throw new DomainException("A photo must be a JPEG, PNG or WebP image.");
        }

        if (length <= 0 || length > MaxBytes)
        {
            throw new DomainException("A photo can be at most 2 MB.");
        }

        return extension;
    }

    /// <summary>Demo copies are deleted straight from the database, which would leave their files behind.</summary>
    private void CheckCanUpload(User me)
    {
        if (me.IsDemo)
        {
            throw new ForbiddenException("Photos can't be uploaded in the demo.");
        }

        if (!storage.IsAvailable)
        {
            throw new StorageUnavailableException("File storage is not configured.");
        }
    }

    private async Task<string> SaveAsync(
        string folder, string extension, Stream content, string contentType, CancellationToken cancellationToken)
    {
        var key = $"{folder}/{Guid.NewGuid():N}.{extension}";
        await storage.SaveAsync(key, content, contentType.ToLowerInvariant(), cancellationToken);
        return key;
    }

    private async Task<PhotoFile> OpenAsync(string? key, Guid ownerId, CancellationToken cancellationToken)
    {
        if (key is null || !storage.IsAvailable)
        {
            throw new NotFoundException("Photo", ownerId);
        }

        var content = await storage.OpenAsync(key, cancellationToken) ?? throw new NotFoundException("Photo", ownerId);
        var extension = Path.GetExtension(key).TrimStart('.');
        return new PhotoFile(content, Extensions.First(e => e.Value == extension).Key);
    }

    private async Task<Domain.Groups.Group> GetForManagerAsync(Guid groupId, Guid userId, CancellationToken cancellationToken)
    {
        var group = await groups.GetForMemberAsync(groupId, userId, cancellationToken);
        if (group.OwnerUserId != userId)
        {
            throw new ForbiddenException("Only the group's manager can change its photo.");
        }

        return group;
    }
}
