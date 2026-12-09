using System.Diagnostics;
using FinanceProcessor.Infrastructure.Core.Correlation;

namespace FinanceProcessor.Infrastructure.Core.Messaging;

public static class MessageHeaders
{
    public const string CorrelationId = Correlation.CorrelationId.HeaderName;

    /// <summary>W3C trace context, so the trace of the request continues in the consumer.</summary>
    public const string TraceParent = "traceparent";

    /// <summary>The headers to send with a message: the correlation id and the current trace context, when present.</summary>
    public static IReadOnlyDictionary<string, string> Create(string? correlationId)
    {
        var headers = new Dictionary<string, string>();

        if (Correlation.CorrelationId.IsValid(correlationId))
            headers[CorrelationId] = correlationId!;

        if (Activity.Current is { IdFormat: ActivityIdFormat.W3C } activity)
            headers[TraceParent] = activity.Id!;

        return headers;
    }
}
