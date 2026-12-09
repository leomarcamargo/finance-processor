using System.Diagnostics.Metrics;

namespace FinanceProcessor.Worker.DataImporter.Importing;

/// <summary>
/// Business metrics of the imports. The tags have a few fixed values, so the number of time series stays small.
/// </summary>
public sealed class ImportMetrics
{
    public const string MeterName = "FinanceProcessor.Worker.DataImporter";

    private readonly Counter<long> _imports;
    private readonly Counter<long> _transactions;
    private readonly Histogram<double> _duration;

    public ImportMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);

        _imports = meter.CreateCounter<long>("finance_processor.imports",
            unit: "{file}",
            description: "Import requests handled, by outcome: imported, failed, or skipped (a duplicated request).");

        _transactions = meter.CreateCounter<long>("finance_processor.transactions.imported",
            unit: "{transaction}",
            description: "Transactions saved by the imports.");

        _duration = meter.CreateHistogram<double>("finance_processor.import.duration",
            unit: "s",
            description: "Time to handle an import request, retries included.");
    }

    public void Imported(int transactionCount,
        TimeSpan duration)
    {
        _imports.Add(1, new KeyValuePair<string, object?>("outcome", "imported"));
        _transactions.Add(transactionCount);
        _duration.Record(duration.TotalSeconds, new KeyValuePair<string, object?>("outcome", "imported"));
    }

    public void Failed(TimeSpan duration)
    {
        _imports.Add(1, new KeyValuePair<string, object?>("outcome", "failed"));
        _duration.Record(duration.TotalSeconds, new KeyValuePair<string, object?>("outcome", "failed"));
    }

    public void Skipped() => _imports.Add(1, new KeyValuePair<string, object?>("outcome", "skipped"));
}
