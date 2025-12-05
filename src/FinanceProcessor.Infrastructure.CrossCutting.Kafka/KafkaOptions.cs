namespace FinanceProcessor.Infrastructure.CrossCutting.Kafka;

public class KafkaOptions
{
    public required string BootstrapServers { get; set; }
    public required string GroupId { get; set; }
}