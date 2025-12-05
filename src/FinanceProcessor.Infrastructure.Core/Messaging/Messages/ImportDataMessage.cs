namespace FinanceProcessor.Infrastructure.Core.Messaging.Messages;

public record ImportDataMessage(Guid FileUploadId)
{
    public Guid FileUploadId { get; set; } = FileUploadId;
}