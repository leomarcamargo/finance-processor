namespace FinanceProcessor.Infrastructure.Core.Storage;

/// <summary>Stores the original files.</summary>
public interface IStorageProvider
{
    /// <summary>Stores a file. Fails if a file with the same name already exists.</summary>
    /// <param name="fileContent">The content of the file.</param>
    /// <param name="blobName">The name of the file in the container.</param>
    /// <param name="containerName">The container, created when it does not exist.</param>
    /// <param name="cancellationToken">Cancels the upload.</param>
    Task UploadFileAsync(byte[] fileContent,
        string blobName,
        string containerName,
        CancellationToken cancellationToken);

    /// <summary>Reads a file.</summary>
    /// <param name="blobName">The name of the file in the container.</param>
    /// <param name="containerName">The container.</param>
    /// <param name="cancellationToken">Cancels the download.</param>
    /// <returns>The content of the file.</returns>
    Task<byte[]> DownloadFileAsync(string blobName,
        string containerName,
        CancellationToken cancellationToken);

    /// <summary>Deletes a file, when it exists.</summary>
    /// <param name="blobName">The name of the file in the container.</param>
    /// <param name="containerName">The container.</param>
    /// <param name="cancellationToken">Cancels the deletion.</param>
    Task DeleteFileAsync(string blobName,
        string containerName,
        CancellationToken cancellationToken);
}
