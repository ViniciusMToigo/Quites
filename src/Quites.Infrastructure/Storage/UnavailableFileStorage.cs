using Quites.Application.Abstractions.Storage;
using Quites.Application.Common.Exceptions;

namespace Quites.Infrastructure.Storage;

/// <summary>No storage configured: the app works, but receipts can't be attached (503).</summary>
public sealed class UnavailableFileStorage : IFileStorage
{
    public bool IsAvailable => false;

    public Task SaveAsync(string key, Stream content, string contentType, CancellationToken cancellationToken) =>
        throw new StorageUnavailableException("Receipt storage is not configured.");

    public Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken) => Task.FromResult<Stream?>(null);

    public Task DeleteAsync(string key, CancellationToken cancellationToken) => Task.CompletedTask;
}
