using System.Security.Cryptography;
using Azure.Storage.Blobs;
using FinanceProcessor.Infrastructure.Core.Storage;

namespace FinanceProcessor.Infrastructure.CrossCutting.StorageAccount;

public class StorageAccountProvider(BlobServiceClient blobServiceClient)
    : IStorageProvider
{
    public async Task<string> UploadFileAsync(byte[] fileContent,
        string fileName,
        string containerName,
        CancellationToken cancellationToken = default)
    {
        if (fileContent == null || fileContent.Length == 0)
            throw new ArgumentException("File content cannot be empty.", nameof(fileContent));

        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("File name cannot be empty.", nameof(fileName));

        var containerClient = blobServiceClient.GetBlobContainerClient(containerName);

        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
        var blobName = $"uploads/{timestamp}_{Path.GetFileName(fileName)}";

        try
        {
            await containerClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

            var blobClient = containerClient.GetBlobClient(blobName);

            using var stream = new MemoryStream(fileContent);
            await blobClient.UploadAsync(stream, overwrite: false, cancellationToken: cancellationToken);

            return blobName;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to upload file '{fileName}' to blob storage.", ex);
        }
    }

    public async Task<byte[]> DownloadFileAsync(string blobPath,
        string containerName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(blobPath))
            throw new ArgumentException("Blob path cannot be empty.", nameof(blobPath));

        try
        {
            var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
            var blobName = ExtractBlobName(blobPath);
            var blobClient = containerClient.GetBlobClient(blobName);

            using var memoryStream = new MemoryStream();
            await blobClient.DownloadToAsync(memoryStream, cancellationToken: cancellationToken);
            return memoryStream.ToArray();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to download file from blob storage: {blobPath}", ex);
        }
    }

    public async Task DeleteFileAsync(string blobPath,
        string containerName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(blobPath))
            throw new ArgumentException("Blob path cannot be empty.", nameof(blobPath));

        try
        {
            var containerClient = blobServiceClient.GetBlobContainerClient(containerName);
            var blobName = ExtractBlobName(blobPath);
            var blobClient = containerClient.GetBlobClient(blobName);
            await blobClient.DeleteAsync(cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to delete file from blob storage: {blobPath}", ex);
        }
    }

    public string CalculateFileHash(byte[] fileContent)
    {
        if (fileContent == null || fileContent.Length == 0)
            throw new ArgumentException("File content cannot be empty.", nameof(fileContent));

        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(fileContent);
        return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
    }

    private static string ExtractBlobName(string blobPath)
    {
        if (string.IsNullOrWhiteSpace(blobPath))
            return blobPath;

        // If it's already a simple path (like "uploads/..."), return as is
        if (!blobPath.Contains("://"))
            return blobPath;

        // If it's a full URI, extract the blob name from it
        if (Uri.TryCreate(blobPath, UriKind.Absolute, out var uri))
        {
            var path = uri.AbsolutePath;
            // Remove container name from path if present (e.g., "/cnab-files/uploads/...")
            var parts = path.Split('/', System.StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1)
                return string.Join("/", parts.Skip(1));
            
            return path.StartsWith("/") ? path.Substring(1) : path;
        }

        return blobPath;
    }
}