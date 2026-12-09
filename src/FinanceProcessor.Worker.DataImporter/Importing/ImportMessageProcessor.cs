using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using FinanceProcessor.Application.Cnab;
using FinanceProcessor.Infrastructure.Core.Correlation;
using FinanceProcessor.Infrastructure.Core.Messaging;
using FinanceProcessor.Infrastructure.Core.Messaging.Messages;
using Microsoft.Extensions.Options;
using Polly;
using Polly.Retry;

namespace FinanceProcessor.Worker.DataImporter.Importing;

/// <summary>
/// Handles one import request. Transient failures are retried with exponential backoff, each attempt in its own
/// service scope (a fresh <c>DbContext</c>). A file that is invalid, changed, or still failing after the last attempt
/// is marked as failed, so the message never blocks the partition and the failure is visible in the API.
/// </summary>
public sealed partial class ImportMessageProcessor
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ImportMetrics _metrics;
    private readonly ILogger<ImportMessageProcessor> _logger;
    private readonly ResiliencePipeline _retryPipeline;

    public ImportMessageProcessor(IServiceScopeFactory scopeFactory,
        IOptions<ImportOptions> options,
        ImportMetrics metrics,
        ILogger<ImportMessageProcessor> logger)
    {
        _scopeFactory = scopeFactory;
        _metrics = metrics;
        _logger = logger;

        var settings = options.Value;
        _retryPipeline = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = settings.MaxAttempts - 1,
                Delay = settings.InitialDelay,
                MaxDelay = settings.MaxDelay,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                ShouldHandle = new PredicateBuilder().Handle<Exception>(IsTransient),
                OnRetry = args =>
                {
                    LogRetrying(args.Outcome.Exception, args.AttemptNumber + 1, args.RetryDelay);
                    return default;
                }
            })
            .Build();
    }

    public async Task ProcessAsync(ConsumeResult<string, string> result,
        CancellationToken cancellationToken)
    {
        // Every log line and span of this message carries the correlation id and continues the trace of the upload.
        using var logScope = _logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = ReadHeader(result, MessageHeaders.CorrelationId, CorrelationId.IsValid),
            ["KafkaOffset"] = $"{result.Topic}[{result.Partition.Value}]@{result.Offset.Value}"
        });

        using var activity = ImportTelemetry.ActivitySource.StartActivity("import-data process",
            ActivityKind.Consumer,
            ReadHeader(result, MessageHeaders.TraceParent, value => ActivityContext.TryParse(value, null, out _)));
        activity?.SetTag("messaging.system", "kafka");
        activity?.SetTag("messaging.destination.name", result.Topic);
        activity?.SetTag("messaging.kafka.offset", result.Offset.Value);

        var message = Deserialize(result);
        if (message is null)
        {
            // Nothing can make an unreadable message valid, so it is logged and skipped.
            LogMalformed(result.Message.Key);
            _metrics.Skipped();
            activity?.SetStatus(ActivityStatusCode.Error, "Malformed message");
            return;
        }

        activity?.SetTag("finance_processor.file_upload_id", message.FileUploadId);
        var started = Stopwatch.GetTimestamp();

        try
        {
            var importResult = await _retryPipeline.ExecuteAsync(async token =>
                {
                    await using var scope = _scopeFactory.CreateAsyncScope();
                    var importer = scope.ServiceProvider.GetRequiredService<FileImporter>();
                    return await importer.ImportAsync(message.FileUploadId, token);
                },
                cancellationToken);

            activity?.SetTag("finance_processor.import_outcome", importResult.Outcome.ToString());

            if (importResult.Outcome == ImportOutcome.Imported)
                _metrics.Imported(importResult.TransactionCount, Stopwatch.GetElapsedTime(started));
            else
                _metrics.Skipped();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogImportFailed(ex, message.FileUploadId);
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            await MarkFailedAsync(message.FileUploadId, Describe(ex), cancellationToken);
            _metrics.Failed(Stopwatch.GetElapsedTime(started));
        }
    }

    private async Task MarkFailedAsync(Guid fileUploadId,
        string reason,
        CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FileImporter>().MarkFailedAsync(fileUploadId, reason, cancellationToken);
    }

    private static bool IsTransient(Exception exception) =>
        exception is not (OperationCanceledException or CnabFormatException or FileIntegrityException);

    private static string Describe(Exception exception) => exception switch
    {
        CnabFormatException format => format.Message,
        FileIntegrityException integrity => integrity.Message,
        _ => $"The import failed after all attempts: {exception.GetType().Name}: {exception.Message}"
    };

    private static ImportDataMessage? Deserialize(ConsumeResult<string, string> result)
    {
        if (string.IsNullOrWhiteSpace(result.Message.Value))
            return null;

        try
        {
            var message = JsonSerializer.Deserialize<ImportDataMessage>(result.Message.Value, MessagingJson.Options);
            return message is { FileUploadId: var id } && id != Guid.Empty ? message : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? ReadHeader(ConsumeResult<string, string> result,
        string name,
        Func<string, bool> isValid)
    {
        if (result.Message.Headers is null || !result.Message.Headers.TryGetLastBytes(name, out var bytes))
            return null;

        var value = Encoding.UTF8.GetString(bytes);
        return isValid(value) ? value : null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Import attempt {Attempt} failed. Retrying in {Delay}.")]
    private partial void LogRetrying(Exception? exception,
        int attempt,
        TimeSpan delay);

    [LoggerMessage(Level = LogLevel.Error, Message = "Skipping a malformed import request (key {Key}).")]
    private partial void LogMalformed(string? key);

    [LoggerMessage(Level = LogLevel.Error, Message = "The import of file upload {FileUploadId} failed and the file is marked as failed.")]
    private partial void LogImportFailed(Exception exception,
        Guid fileUploadId);
}
