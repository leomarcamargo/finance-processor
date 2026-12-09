namespace FinanceProcessor.Contracts.FileUploads;

/// <summary>An upload and the state of its import.</summary>
/// <param name="FileUploadId">The id of the upload.</param>
/// <param name="FileName">The name of the file, as uploaded.</param>
/// <param name="FileSizeBytes">The size of the file.</param>
/// <param name="FileHash">SHA-256 of the content, in lowercase hexadecimal.</param>
/// <param name="UploadedAt">When the file was uploaded (UTC).</param>
/// <param name="Status">The import status.</param>
/// <param name="ProcessedAt">When the import finished (UTC), if it did.</param>
/// <param name="TransactionCount">Transactions imported, once the file is imported.</param>
/// <param name="NetAmount">Sum of the signed amounts, once the file is imported.</param>
/// <param name="FailureReason">Why the import failed, if it did.</param>
/// <param name="CorrelationId">The correlation id of the upload request, to search the logs.</param>
public sealed record FileUploadDetailsDto(
    Guid FileUploadId,
    string FileName,
    long FileSizeBytes,
    string FileHash,
    DateTimeOffset UploadedAt,
    FileUploadStatus Status,
    DateTimeOffset? ProcessedAt,
    int? TransactionCount,
    decimal? NetAmount,
    string? FailureReason,
    string? CorrelationId);
