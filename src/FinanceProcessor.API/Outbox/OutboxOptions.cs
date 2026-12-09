using System.ComponentModel.DataAnnotations;

namespace FinanceProcessor.API.Outbox;

public class OutboxOptions
{
    public const string SectionName = "Outbox";

    /// <summary>How often the publisher looks for import requests that were not published.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "01:00:00")]
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// An upload is retried only after this delay, so the publisher does not race the request that is still
    /// publishing it.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "01:00:00")]
    public TimeSpan GracePeriod { get; set; } = TimeSpan.FromSeconds(30);

    [Range(1, 1000)]
    public int BatchSize { get; set; } = 50;
}
