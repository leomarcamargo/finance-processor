namespace FinanceProcessor.Infrastructure.Core.Messaging;

/// <summary>Publishes messages to the message broker.</summary>
public interface IMessagingProvider
{
    /// <summary>
    /// Publishes a message and waits until the broker acknowledges it.
    /// </summary>
    /// <typeparam name="T">The type of the message, serialized as JSON.</typeparam>
    /// <param name="topic">The topic to publish to.</param>
    /// <param name="key">Messages with the same key go to the same partition, in order.</param>
    /// <param name="message">The message to publish.</param>
    /// <param name="headers">Metadata such as the correlation id and the trace context.</param>
    /// <param name="cancellationToken">Stops waiting for the acknowledgment.</param>
    Task ProduceAsync<T>(string topic,
        string key,
        T message,
        IReadOnlyDictionary<string, string> headers,
        CancellationToken cancellationToken);
}
