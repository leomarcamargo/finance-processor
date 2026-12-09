using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using FinanceProcessor.Infrastructure.Core.Messaging;

namespace FinanceProcessor.Infrastructure.CrossCutting.Kafka;

public class KafkaMessagingProvider(IProducer<string, string> producer) : IMessagingProvider
{
    public async Task ProduceAsync<T>(string topic,
        string key,
        T message,
        IReadOnlyDictionary<string, string> headers,
        CancellationToken cancellationToken)
    {
        var kafkaHeaders = new Headers();
        foreach (var (name, value) in headers)
            kafkaHeaders.Add(name, Encoding.UTF8.GetBytes(value));

        await producer.ProduceAsync(topic, new Message<string, string>
        {
            Key = key,
            Value = JsonSerializer.Serialize(message, MessagingJson.Options),
            Headers = kafkaHeaders
        }, cancellationToken);
    }
}
