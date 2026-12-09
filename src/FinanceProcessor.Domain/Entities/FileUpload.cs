using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Domain.Enums;

namespace FinanceProcessor.Domain.Entities;

/// <summary>
/// An uploaded CNAB file and its import life cycle: <see cref="FileUploadStatus.Pending"/> →
/// <see cref="FileUploadStatus.Processing"/> → <see cref="FileUploadStatus.Imported"/> or
/// <see cref="FileUploadStatus.Failed"/>. The row is also the outbox of its import request:
/// <see cref="PublishedAt"/> stays empty until the request reaches Kafka.
/// </summary>
public class FileUpload : Entity
{
    public const int MaxFileNameLength = 255;
    public const int MaxFailureReasonLength = 1000;

    private FileUpload()
    {
    }

    public string FileName { get; private set; } = null!;

    public string BlobPath { get; private set; } = null!;

    public long FileSizeBytes { get; private set; }

    /// <summary>SHA-256 of the content, in lowercase hexadecimal. Unique: the same file is imported only once.</summary>
    public string FileHash { get; private set; } = null!;

    public DateTimeOffset UploadedAt { get; private set; }

    /// <summary>The correlation id of the upload request, sent again with the import request.</summary>
    public string? CorrelationId { get; private set; }

    public FileUploadStatus Status { get; private set; }

    /// <summary>When the import request reached Kafka; empty while it still has to be published.</summary>
    public DateTimeOffset? PublishedAt { get; private set; }

    public DateTimeOffset? ProcessedAt { get; private set; }

    public int? TransactionCount { get; private set; }

    /// <summary>Sum of the signed amounts of the imported transactions.</summary>
    public decimal? NetAmount { get; private set; }

    public string? FailureReason { get; private set; }

    /// <summary>Optimistic concurrency token, so two workers never both move the same file forward.</summary>
    public byte[] RowVersion { get; private set; } = [];

    public bool IsFinal => Status is FileUploadStatus.Imported or FileUploadStatus.Failed;

    public static FileUpload Create(Guid id,
        string fileName,
        string blobPath,
        long fileSizeBytes,
        string fileHash,
        string? correlationId,
        DateTimeOffset uploadedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(blobPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileHash);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(fileName.Length, MaxFileNameLength, nameof(fileName));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fileSizeBytes);

        return new FileUpload
        {
            Id = id,
            FileName = fileName,
            BlobPath = blobPath,
            FileSizeBytes = fileSizeBytes,
            FileHash = fileHash,
            CorrelationId = correlationId,
            UploadedAt = uploadedAt,
            Status = FileUploadStatus.Pending
        };
    }

    /// <summary>Records that the import request reached Kafka. Publishing again keeps the first date.</summary>
    public void MarkPublished(DateTimeOffset publishedAt) => PublishedAt ??= publishedAt;

    /// <summary>
    /// Starts the import. A file already in <see cref="FileUploadStatus.Processing"/> can start again, because a worker
    /// may have stopped in the middle of it and the request is delivered again.
    /// </summary>
    public void StartProcessing()
    {
        if (IsFinal)
            throw new InvalidOperationException($"File upload {Id} is already {Status} and cannot be processed again.");

        Status = FileUploadStatus.Processing;
    }

    public void CompleteImport(int transactionCount,
        decimal netAmount,
        DateTimeOffset processedAt)
    {
        if (Status != FileUploadStatus.Processing)
            throw new InvalidOperationException($"File upload {Id} must be {FileUploadStatus.Processing} to complete, but it is {Status}.");

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(transactionCount);

        Status = FileUploadStatus.Imported;
        TransactionCount = transactionCount;
        NetAmount = netAmount;
        ProcessedAt = processedAt;
        FailureReason = null;
    }

    public void Fail(string reason,
        DateTimeOffset processedAt)
    {
        if (IsFinal)
            throw new InvalidOperationException($"File upload {Id} is already {Status} and cannot fail.");

        ArgumentException.ThrowIfNullOrWhiteSpace(reason);

        Status = FileUploadStatus.Failed;
        FailureReason = reason.Length <= MaxFailureReasonLength ? reason : reason[..MaxFailureReasonLength];
        ProcessedAt = processedAt;
    }
}
