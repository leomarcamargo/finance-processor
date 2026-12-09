namespace FinanceProcessor.Infrastructure.Core.Messaging.Messages;

/// <summary>Asks the worker to import an uploaded file. The message key is the id of the upload.</summary>
/// <param name="FileUploadId">The upload to import.</param>
public sealed record ImportDataMessage(Guid FileUploadId);
