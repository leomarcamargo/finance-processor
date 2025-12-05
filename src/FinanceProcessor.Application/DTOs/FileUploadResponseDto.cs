namespace FinanceProcessor.Application.DTOs;

public class FileUploadResponseDto
{
    public Guid FileUploadId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
}
