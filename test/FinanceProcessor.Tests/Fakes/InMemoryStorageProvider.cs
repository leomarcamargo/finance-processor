using System.Collections.Concurrent;
using FinanceProcessor.Infrastructure.Core.Storage;

namespace FinanceProcessor.Tests.Fakes;

/// <summary>Blob storage in memory. <see cref="FailuresBeforeSuccess"/> makes the next downloads fail.</summary>
internal sealed class InMemoryStorageProvider : IStorageProvider
{
    private readonly ConcurrentDictionary<string, byte[]> _blobs = new();

    public int FailuresBeforeSuccess { get; set; }

    public int DownloadAttempts { get; private set; }

    public Task UploadFileAsync(byte[] fileContent,
        string blobName,
        string containerName,
        CancellationToken cancellationToken)
    {
        if (!_blobs.TryAdd($"{containerName}/{blobName}", fileContent))
            throw new InvalidOperationException($"Blob {blobName} already exists.");

        return Task.CompletedTask;
    }

    public Task<byte[]> DownloadFileAsync(string blobName,
        string containerName,
        CancellationToken cancellationToken)
    {
        DownloadAttempts++;

        if (FailuresBeforeSuccess > 0)
        {
            FailuresBeforeSuccess--;
            throw new IOException("Storage is unavailable.");
        }

        return Task.FromResult(_blobs[$"{containerName}/{blobName}"]);
    }

    public Task DeleteFileAsync(string blobName,
        string containerName,
        CancellationToken cancellationToken)
    {
        _blobs.TryRemove($"{containerName}/{blobName}", out _);
        return Task.CompletedTask;
    }

    /// <summary>Replaces the content of a blob, as if it changed after the upload.</summary>
    public void Overwrite(string blobName,
        string containerName,
        byte[] content) => _blobs[$"{containerName}/{blobName}"] = content;
}
