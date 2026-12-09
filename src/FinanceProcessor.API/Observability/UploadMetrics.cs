using System.Diagnostics.Metrics;

namespace FinanceProcessor.API.Observability;

/// <summary>
/// Business metrics of the uploads. The tags have a few fixed values, so the number of time series stays small.
/// </summary>
public sealed class UploadMetrics
{
    public const string MeterName = "FinanceProcessor.Api";

    private readonly Counter<long> _uploads;
    private readonly Counter<long> _publishFailures;

    public UploadMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);

        _uploads = meter.CreateCounter<long>("finance_processor.uploads",
            unit: "{upload}",
            description: "Uploads received, by outcome: accepted, invalid, or duplicate.");

        _publishFailures = meter.CreateCounter<long>("finance_processor.import_requests.publish_failures",
            unit: "{request}",
            description: "Import requests that could not be published and were left to the outbox.");
    }

    public void Accepted() => _uploads.Add(1, new KeyValuePair<string, object?>("outcome", "accepted"));

    public void Invalid() => _uploads.Add(1, new KeyValuePair<string, object?>("outcome", "invalid"));

    public void Duplicate() => _uploads.Add(1, new KeyValuePair<string, object?>("outcome", "duplicate"));

    public void PublishFailed() => _publishFailures.Add(1);
}
