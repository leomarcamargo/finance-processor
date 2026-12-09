using Confluent.Kafka;
using FinanceProcessor.Infrastructure.Core.Messaging;
using FinanceProcessor.Worker.DataImporter.Importing;

namespace FinanceProcessor.Worker.DataImporter;

/// <summary>
/// Consumes the import requests one at a time and commits the offset of a message only after it was handled. A crash
/// or a shutdown in the middle makes Kafka deliver the message again, and the import is idempotent, so a message is
/// never lost and a file is never imported twice (at-least-once delivery, exactly-once effect).
/// </summary>
public sealed partial class Worker(IConsumer<string, string> consumer,
    ImportMessageProcessor processor,
    ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Consume() blocks, so control goes back to the host first.
        await Task.Yield();

        consumer.Subscribe(TopicName.ImportData);
        LogSubscribed(TopicName.ImportData);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string> result;

                try
                {
                    result = consumer.Consume(stoppingToken);
                }
                catch (ConsumeException ex)
                {
                    LogConsumeFailed(ex, ex.Error.Reason);
                    continue;
                }

                await processor.ProcessAsync(result, stoppingToken);

                try
                {
                    consumer.Commit(result);
                }
                catch (KafkaException ex)
                {
                    // For example, the partition was revoked by a rebalance. The message is delivered again, and the
                    // import skips a file that is already imported.
                    LogCommitFailed(ex, result.Offset.Value);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Shutting down. The message being handled, if any, was not committed and will be delivered again.
        }
        finally
        {
            // Leaves the consumer group at once, so its partitions are reassigned without waiting for a timeout.
            consumer.Close();
            LogStopped();
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Subscribed to {Topic}.")]
    private partial void LogSubscribed(string topic);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not consume a message: {Reason}.")]
    private partial void LogConsumeFailed(Exception exception,
        string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not commit offset {Offset}. The message will be delivered again.")]
    private partial void LogCommitFailed(Exception exception,
        long offset);

    [LoggerMessage(Level = LogLevel.Information, Message = "The consumer left the group.")]
    private partial void LogStopped();
}
