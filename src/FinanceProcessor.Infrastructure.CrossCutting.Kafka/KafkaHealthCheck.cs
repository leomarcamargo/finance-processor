using Confluent.Kafka;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace FinanceProcessor.Infrastructure.CrossCutting.Kafka;

/// <summary>
/// Healthy when the brokers answer a metadata request. It only reads, so a health probe never writes messages to a
/// topic.
/// </summary>
public sealed class KafkaHealthCheck(IOptions<KafkaOptions> options) : IHealthCheck
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = options.Value.BootstrapServers }).Build();
            var metadata = admin.GetMetadata(Timeout);

            return Task.FromResult(metadata.Brokers.Count > 0
                ? HealthCheckResult.Healthy()
                : new HealthCheckResult(context.Registration.FailureStatus, "No Kafka broker is available."));
        }
        catch (KafkaException ex)
        {
            return Task.FromResult(new HealthCheckResult(context.Registration.FailureStatus, "Kafka is unavailable.", ex));
        }
    }
}
