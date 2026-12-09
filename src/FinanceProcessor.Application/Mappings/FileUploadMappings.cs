using FinanceProcessor.Contracts.FileUploads;
using FinanceProcessor.Domain.Entities;
using DomainStatus = FinanceProcessor.Domain.Enums.FileUploadStatus;

namespace FinanceProcessor.Application.Mappings;

public static class FileUploadMappings
{
    extension(FileUpload upload)
    {
        public FileUploadDetailsDto ToDetailsDto() => new(
            upload.Id,
            upload.FileName,
            upload.FileSizeBytes,
            upload.FileHash,
            upload.UploadedAt,
            upload.Status.ToContract(),
            upload.ProcessedAt,
            upload.TransactionCount,
            upload.NetAmount,
            upload.FailureReason,
            upload.CorrelationId);

        public FileUploadResponseDto ToResponseDto() => new(
            upload.Id,
            upload.FileName,
            upload.FileSizeBytes,
            upload.UploadedAt,
            upload.Status.ToContract());
    }

    extension(DomainStatus status)
    {
        public FileUploadStatus ToContract() => status switch
        {
            DomainStatus.Pending => FileUploadStatus.Pending,
            DomainStatus.Processing => FileUploadStatus.Processing,
            DomainStatus.Imported => FileUploadStatus.Imported,
            DomainStatus.Failed => FileUploadStatus.Failed,
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown file upload status.")
        };
    }
}
