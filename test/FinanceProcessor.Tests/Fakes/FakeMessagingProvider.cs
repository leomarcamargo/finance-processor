using FinanceProcessor.Infrastructure.Core.Messaging;

namespace FinanceProcessor.Tests.Fakes;

/// <summary>Records the published messages. While <see cref="IsAvailable"/> is false, publishing fails.</summary>
internal sealed class FakeMessagingProvider : IMessagingProvider
{
    public bool IsAvailable { get; set; } = true;

    public List<(string Topic, string Key, object? Message, IReadOnlyDictionary<string, string> Headers)> Published { get; } = [];

    public Task ProduceAsync<T>(string topic,
        string key,
        T message,
        IReadOnlyDictionary<string, string> headers,
        CancellationToken cancellationToken)
    {
        if (!IsAvailable)
            throw new InvalidOperationException("Kafka is unavailable.");

        Published.Add((topic, key, message, headers));
        return Task.CompletedTask;
    }
}
