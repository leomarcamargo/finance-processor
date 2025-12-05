namespace FinanceProcessor.Infrastructure.Core.Storage;

public interface IStorageProvider
{
    Task<string> UploadFileAsync(byte[] fileContent,
        string fileName,
        string containerName,
        CancellationToken cancellationToken = default);

    Task<byte[]> DownloadFileAsync(string blobPath, 
        string containerName,
        CancellationToken cancellationToken = default);

    Task DeleteFileAsync(string blobPath, 
        string containerName,
        CancellationToken cancellationToken = default);

    string CalculateFileHash(byte[] fileContent);
}