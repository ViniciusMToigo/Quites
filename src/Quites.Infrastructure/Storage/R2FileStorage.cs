using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using Quites.Application.Abstractions.Storage;
using Quites.Application.Common.Exceptions;

namespace Quites.Infrastructure.Storage;

/// <summary>Files in a Cloudflare R2 bucket, through its S3-compatible API.</summary>
public sealed class R2FileStorage : IFileStorage, IDisposable
{
    private readonly AmazonS3Client _client;
    private readonly string _bucket;

    public R2FileStorage(IOptions<FileStorageOptions> options)
    {
        var settings = options.Value;
        _bucket = settings.R2Bucket!;
        _client = new AmazonS3Client(
            new BasicAWSCredentials(settings.R2AccessKeyId, settings.R2SecretAccessKey),
            new AmazonS3Config
            {
                ServiceURL = $"https://{settings.R2AccountId}.r2.cloudflarestorage.com",
                AuthenticationRegion = "auto",
                ForcePathStyle = true,
                // R2 doesn't support every checksum the SDK sends by default.
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
            });
    }

    public bool IsAvailable => true;

    public async Task SaveAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        try
        {
            await _client.PutObjectAsync(
                new PutObjectRequest
                {
                    BucketName = _bucket,
                    Key = key,
                    InputStream = content,
                    ContentType = contentType,
                    DisablePayloadSigning = true,
                    AutoCloseStream = false,
                },
                cancellationToken);
        }
        catch (AmazonServiceException exception)
        {
            throw new StorageUnavailableException("The receipt could not be stored.", exception);
        }
    }

    public async Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _client.GetObjectAsync(_bucket, key, cancellationToken);
            return response.ResponseStream;
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
        catch (AmazonServiceException exception)
        {
            throw new StorageUnavailableException("The receipt could not be read.", exception);
        }
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken) =>
        _client.DeleteObjectAsync(_bucket, key, cancellationToken);

    public void Dispose() => _client.Dispose();
}
