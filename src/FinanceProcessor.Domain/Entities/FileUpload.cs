namespace FinanceProcessor.Domain.Entities;

public class FileUpload : Abstractions.Entity
{
    public required string FileName { get; set; }
    public required string BlobPath { get; set; }
    public long FileSizeBytes { get; set; }
    public string? FileHash { get; set; }
    public DateTime UploadedAt { get; set; }
}