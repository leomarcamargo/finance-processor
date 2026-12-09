using Confluent.Kafka;
using Confluent.Kafka.Admin;
using FinanceProcessor.Infrastructure.Core.Messaging;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FinanceProcessor.Infrastructure.CrossCutting.Kafka;

/// <summary>
/// Creates the topics with the configured number of partitions before the application starts. Without it, the broker
/// creates a topic on first use with a single partition, and only one worker could ever import.
/// </summary>
public sealed partial class KafkaTopicInitializer(IOptions<KafkaOptions> options,
    ILogger<KafkaTopicInitializer> logger)
    : IHostedService
{
    private static readonly string[] Topics = [TopicName.ImportData];

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = settings.BootstrapServers }).Build();

        try
        {
            await admin.CreateTopicsAsync(Topics.Select(topic => new TopicSpecification
            {
                Name = topic,
                NumPartitions = settings.TopicPartitions,
                ReplicationFactor = 1
            }));

            LogTopicsCreated(string.Join(", ", Topics), settings.TopicPartitions);
        }
        catch (CreateTopicsException ex) when (ex.Results.All(r => r.Error.Code is ErrorCode.NoError or ErrorCode.TopicAlreadyExists))
        {
            // The topics already exist.
        }
        catch (KafkaException ex)
        {
            // The application can still start: the broker creates a missing topic on first use, with one partition.
            LogTopicsNotCreated(ex);
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information, Message = "Created Kafka topics {Topics} with {Partitions} partitions.")]
    private partial void LogTopicsCreated(string topics,
        int partitions);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not create the Kafka topics at startup.")]
    private partial void LogTopicsNotCreated(Exception exception);
}
