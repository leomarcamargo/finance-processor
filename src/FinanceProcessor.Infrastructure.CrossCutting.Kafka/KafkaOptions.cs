using System.ComponentModel.DataAnnotations;

namespace FinanceProcessor.Infrastructure.CrossCutting.Kafka;

public class KafkaOptions
{
    public const string SectionName = "Kafka";

    /// <summary>Filled from the <c>kafka</c> connection string that Aspire provides.</summary>
    [Required]
    public string BootstrapServers { get; set; } = string.Empty;

    /// <summary>Partitions of the topics created at startup. More partitions let more workers import in parallel.</summary>
    [Range(1, 100)]
    public int TopicPartitions { get; set; } = 3;

    /// <summary>
    /// How long the producer keeps trying to deliver a message. It is short on purpose: a request should fail fast
    /// when Kafka is down, because the outbox publisher sends the message again later.
    /// </summary>
    [Range(typeof(TimeSpan), "00:00:01", "00:05:00")]
    public TimeSpan MessageTimeout { get; set; } = TimeSpan.FromSeconds(10);
}
