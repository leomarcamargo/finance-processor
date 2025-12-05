namespace FinanceProcessor.Application.DTOs;

public class FileUploadDetailsDto
{
    public Guid FileUploadId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string FileHash { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
}
