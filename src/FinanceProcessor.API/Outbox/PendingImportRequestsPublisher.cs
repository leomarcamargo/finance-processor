using FinanceProcessor.Domain.Repositories;
using Microsoft.Extensions.Options;

namespace FinanceProcessor.API.Outbox;

/// <summary>
/// Publishes again the import requests that could not be published when the file was uploaded, for example because
/// Kafka was down. It stops a round at the first failure, so it does not hammer a broker that is unavailable.
/// </summary>
public sealed partial class PendingImportRequestsPublisher(IServiceScopeFactory scopeFactory,
    IOptions<OutboxOptions> options,
    TimeProvider timeProvider,
    ILogger<PendingImportRequestsPublisher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        using var timer = new PeriodicTimer(settings.Interval, timeProvider);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await PublishPendingAsync(settings, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                LogRoundFailed(ex);
            }
        }
    }

    public async Task<int> PublishPendingAsync(OutboxOptions settings,
        CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IFileUploadRepository>();
        var publisher = scope.ServiceProvider.GetRequiredService<ImportRequestPublisher>();

        var uploadedBefore = timeProvider.GetUtcNow() - settings.GracePeriod;
        var pending = await repository.GetUnpublishedAsync(uploadedBefore, settings.BatchSize, cancellationToken);

        var published = 0;
        foreach (var upload in pending)
        {
            using var logScope = logger.BeginScope(new Dictionary<string, object?> { ["CorrelationId"] = upload.CorrelationId });

            if (!await publisher.TryPublishAsync(upload, cancellationToken))
                break;

            published++;
            LogRepublished(upload.Id);
        }

        return published;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Published the pending import request of file upload {FileUploadId}.")]
    private partial void LogRepublished(Guid fileUploadId);

    [LoggerMessage(Level = LogLevel.Error, Message = "The round of the pending import requests publisher failed.")]
    private partial void LogRoundFailed(Exception exception);
}
