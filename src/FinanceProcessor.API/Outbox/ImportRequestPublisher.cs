using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Domain.Entities;
using FinanceProcessor.Domain.Exceptions;
using FinanceProcessor.Infrastructure.Core.Messaging;
using FinanceProcessor.Infrastructure.Core.Messaging.Messages;

namespace FinanceProcessor.API.Outbox;

/// <summary>
/// Publishes the import request of an upload and records that it was published. The upload row is the outbox: when
/// publishing fails, <see cref="FileUpload.PublishedAt"/> stays empty and <see cref="PendingImportRequestsPublisher"/>
/// tries again later. A request may therefore be published more than once; the worker imports a file only once.
/// </summary>
public sealed partial class ImportRequestPublisher(IMessagingProvider messagingProvider,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<ImportRequestPublisher> logger)
{
    /// <returns><see langword="true"/> when the request reached Kafka.</returns>
    public async Task<bool> TryPublishAsync(FileUpload upload,
        CancellationToken cancellationToken)
    {
        try
        {
            await messagingProvider.ProduceAsync(TopicName.ImportData,
                upload.Id.ToString(),
                new ImportDataMessage(upload.Id),
                MessageHeaders.Create(upload.CorrelationId),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogPublishFailed(ex, upload.Id);
            return false;
        }

        upload.MarkPublished(timeProvider.GetUtcNow());

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // The worker already started the import, and it records the publication itself.
            LogAlreadyPicked(upload.Id);
        }

        return true;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not publish the import request of file upload {FileUploadId}. It will be published again later.")]
    private partial void LogPublishFailed(Exception exception,
        Guid fileUploadId);

    [LoggerMessage(Level = LogLevel.Debug, Message = "File upload {FileUploadId} was picked by the worker before its publication was recorded.")]
    private partial void LogAlreadyPicked(Guid fileUploadId);
}
