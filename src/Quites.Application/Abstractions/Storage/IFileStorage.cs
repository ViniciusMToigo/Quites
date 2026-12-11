namespace Quites.Application.Abstractions.Storage;

/// <summary>Where files (receipts, profile and group photos) are kept: Cloudflare R2 in production, a folder in development.</summary>
public interface IFileStorage
{
    /// <summary>False when no storage is configured: uploads then answer 503.</summary>
    bool IsAvailable { get; }

    Task SaveAsync(string key, Stream content, string contentType, CancellationToken cancellationToken);

    /// <summary>The file's content, or null if it isn't there.</summary>
    Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken);

    /// <summary>Deletes the file; a missing file is not an error.</summary>
    Task DeleteAsync(string key, CancellationToken cancellationToken);
}
