using Microsoft.Extensions.Logging;
using Quites.Application.Abstractions.Storage;

namespace Quites.Infrastructure.Persistence;

/// <summary>
/// The demo's pictures (people, group covers, a few receipts), shipped inside this assembly and put in
/// the file storage once, under "demo/". Every demo copy points to the same files; they are never
/// deleted (see <see cref="IsShared"/>).
/// </summary>
public sealed class DemoAssets(IFileStorage storage, ILogger<DemoAssets> logger)
{
    public const string Prefix = "demo/";

    public static readonly string[] Names =
    [
        "alice", "bob", "carol", "trip", "apartment", "summer",
        "receipt-airbnb", "receipt-groceries", "receipt-dinner",
    ];

    private static readonly SemaphoreSlim Lock = new(1, 1);

    /// <summary>Storages already checked (in production there is one, a singleton): checked once per process.</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IFileStorage, object> Uploaded = new();

    /// <summary>Files under "demo/" belong to every demo copy: deleting one copy must not remove them.</summary>
    public static bool IsShared(string key) => key.StartsWith(Prefix, StringComparison.Ordinal);

    /// <summary>
    /// Bump when the pictures change: files already in the storage are never replaced, so new versions
    /// go under a new folder.
    /// </summary>
    private const string Version = "v2";

    public static string KeyOf(string name) => $"{Prefix}{Version}/{name}.jpg";

    /// <summary>
    /// Whether the pictures are in the storage (uploading the missing ones the first time). False without
    /// storage, or if it failed: the demo then simply has no pictures.
    /// </summary>
    public async Task<bool> EnsureUploadedAsync(CancellationToken cancellationToken)
    {
        if (!storage.IsAvailable)
        {
            return false;
        }

        if (Uploaded.TryGetValue(storage, out _))
        {
            return true;
        }

        await Lock.WaitAsync(cancellationToken);
        try
        {
            if (!Uploaded.TryGetValue(storage, out _))
            {
                foreach (var name in Names)
                {
                    await using var existing = await storage.OpenAsync(KeyOf(name), cancellationToken);
                    if (existing is not null)
                    {
                        continue;
                    }

                    await using var content = typeof(DemoAssets).Assembly.GetManifestResourceStream($"DemoAssets.{name}.jpg")
                        ?? throw new InvalidOperationException($"Missing demo asset {name}.");
                    await storage.SaveAsync(KeyOf(name), content, "image/jpeg", cancellationToken);
                }

                Uploaded.AddOrUpdate(storage, new object());
            }

            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Could not upload the demo pictures; the demo will have none.");
            return false;
        }
        finally
        {
            Lock.Release();
        }
    }
}
