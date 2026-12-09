using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Domain.Entities;

namespace FinanceProcessor.Domain.Repositories;

/// <summary>Uploaded files.</summary>
public interface IFileUploadRepository : IRepository<FileUpload>
{
    /// <summary>Finds the upload of a content, to detect a duplicate.</summary>
    /// <param name="fileHash">The SHA-256 of the content, in lowercase hexadecimal.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The upload, not tracked, or <see langword="null"/> when the content was never uploaded.</returns>
    Task<FileUpload?> GetByHashAsync(string fileHash,
        CancellationToken cancellationToken);

    /// <summary>Gets the uploads whose import request was never published, the oldest first.</summary>
    /// <param name="uploadedBefore">Only uploads older than this, so a request still being published is left alone.</param>
    /// <param name="maxCount">The most uploads to return.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The uploads, tracked, so their publication can be recorded.</returns>
    Task<IReadOnlyList<FileUpload>> GetUnpublishedAsync(DateTimeOffset uploadedBefore,
        int maxCount,
        CancellationToken cancellationToken);

    /// <summary>Gets a page of uploads, the most recent first.</summary>
    /// <param name="page">The page number, starting at 1.</param>
    /// <param name="pageSize">The number of items of a page.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The uploads of the page, not tracked, and the number of uploads.</returns>
    Task<(IReadOnlyList<FileUpload> Items, int TotalCount)> GetPagedAsync(int page,
        int pageSize,
        CancellationToken cancellationToken);

    /// <summary>Counts the uploads.</summary>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The number of uploads.</returns>
    Task<int> GetCountAsync(CancellationToken cancellationToken);

    /// <summary>Gets the date of the most recent upload.</summary>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The date, or <see langword="null"/> when nothing was uploaded.</returns>
    Task<DateTimeOffset?> GetLastUploadDateAsync(CancellationToken cancellationToken);
}
