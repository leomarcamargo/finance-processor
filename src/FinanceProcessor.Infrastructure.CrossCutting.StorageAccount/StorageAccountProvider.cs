using Azure.Storage.Blobs;
using FinanceProcessor.Infrastructure.Core.Storage;

namespace FinanceProcessor.Infrastructure.CrossCutting.StorageAccount;

public class StorageAccountProvider(BlobServiceClient blobServiceClient) : IStorageProvider
{
    public async Task UploadFileAsync(byte[] fileContent,
        string blobName,
        string containerName,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileContent);
        ArgumentException.ThrowIfNullOrWhiteSpace(blobName);

        var container = blobServiceClient.GetBlobContainerClient(containerName);
        await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        await container.GetBlobClient(blobName)
            .UploadAsync(new BinaryData(fileContent), overwrite: false, cancellationToken);
    }

    public async Task<byte[]> DownloadFileAsync(string blobName,
        string containerName,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(blobName);

        var result = await blobServiceClient.GetBlobContainerClient(containerName)
            .GetBlobClient(blobName)
            .DownloadContentAsync(cancellationToken);

        return result.Value.Content.ToArray();
    }

    public async Task DeleteFileAsync(string blobName,
        string containerName,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(blobName);

        await blobServiceClient.GetBlobContainerClient(containerName)
            .GetBlobClient(blobName)
            .DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }
}
