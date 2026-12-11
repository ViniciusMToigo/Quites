namespace Quites.Infrastructure.Storage;

/// <summary>
/// Where files (receipts, photos) are kept. With the R2 keys set (production), in a Cloudflare R2 bucket; otherwise, with
/// LocalPath set (development), in a folder; with neither, attaching receipts is unavailable (503).
/// </summary>
public sealed class FileStorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>The Cloudflare account id: the bucket lives at https://{id}.r2.cloudflarestorage.com.</summary>
    public string? R2AccountId { get; set; }

    public string? R2AccessKeyId { get; set; }

    public string? R2SecretAccessKey { get; set; }

    public string? R2Bucket { get; set; }

    /// <summary>A folder for receipts when R2 is not configured (development only: Render's disk is wiped on deploy).</summary>
    public string? LocalPath { get; set; }

    public bool HasR2 =>
        !string.IsNullOrWhiteSpace(R2AccountId)
        && !string.IsNullOrWhiteSpace(R2AccessKeyId)
        && !string.IsNullOrWhiteSpace(R2SecretAccessKey)
        && !string.IsNullOrWhiteSpace(R2Bucket);
}
