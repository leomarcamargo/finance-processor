namespace FinanceProcessor.Contracts.FileUploads;

/// <summary>An upload just accepted by the API.</summary>
/// <param name="FileUploadId">The id of the upload.</param>
/// <param name="FileName">The name of the file, as uploaded.</param>
/// <param name="FileSizeBytes">The size of the file.</param>
/// <param name="UploadedAt">When the file was uploaded (UTC).</param>
/// <param name="Status">The import status: <see cref="FileUploadStatus.Pending"/> until the worker picks it up.</param>
public sealed record FileUploadResponseDto(
    Guid FileUploadId,
    string FileName,
    long FileSizeBytes,
    DateTimeOffset UploadedAt,
    FileUploadStatus Status);
