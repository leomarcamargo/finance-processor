using Confluent.Kafka;
using FinanceProcessor.Infrastructure.Core.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FinanceProcessor.Infrastructure.CrossCutting.Kafka;

public static class KafkaServiceExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers an idempotent producer that waits for every in-sync replica (acks=all), so a message the broker
        /// acknowledged is never lost or written twice by a producer retry.
        /// </summary>
        public IServiceCollection AddKafkaProducer(IConfiguration configuration)
        {
            services.AddKafkaCore(configuration);
            services.TryAddSingleton<IMessagingProvider, KafkaMessagingProvider>();
            services.TryAddSingleton<IProducer<string, string>>(serviceProvider =>
            {
                var settings = serviceProvider.GetRequiredService<IOptions<KafkaOptions>>().Value;
                var logger = serviceProvider.GetRequiredService<ILogger<KafkaMessagingProvider>>();

                var config = new ProducerConfig
                {
                    BootstrapServers = settings.BootstrapServers,
                    Acks = Acks.All,
                    EnableIdempotence = true,
                    MessageTimeoutMs = (int)settings.MessageTimeout.TotalMilliseconds
                };

                return new ProducerBuilder<string, string>(config)
                    .SetLogHandler((_, message) => LogKafka(logger, message))
                    .SetErrorHandler((_, error) => logger.LogWarning("Kafka producer error: {Reason}", error.Reason))
                    .Build();
            });

            return services;
        }

        /// <summary>
        /// Registers a consumer that never commits offsets by itself: the application commits a message only after it
        /// was handled, so a crash makes Kafka deliver the message again instead of losing it.
        /// </summary>
        public IServiceCollection AddKafkaConsumer(IConfiguration configuration,
            string groupId)
        {
            services.AddKafkaCore(configuration);
            services.TryAddSingleton<IConsumer<string, string>>(serviceProvider =>
            {
                var settings = serviceProvider.GetRequiredService<IOptions<KafkaOptions>>().Value;
                var logger = serviceProvider.GetRequiredService<ILogger<KafkaTopicInitializer>>();

                var config = new ConsumerConfig
                {
                    BootstrapServers = settings.BootstrapServers,
                    GroupId = groupId,
                    AutoOffsetReset = AutoOffsetReset.Earliest,
                    EnableAutoCommit = false,
                    PartitionAssignmentStrategy = PartitionAssignmentStrategy.CooperativeSticky
                };

                return new ConsumerBuilder<string, string>(config)
                    .SetLogHandler((_, message) => LogKafka(logger, message))
                    .SetErrorHandler((_, error) => logger.LogWarning("Kafka consumer error: {Reason}", error.Reason))
                    .Build();
            });

            return services;
        }

        private void AddKafkaCore(IConfiguration configuration)
        {
            services.AddOptions<KafkaOptions>()
                .Bind(configuration.GetSection(KafkaOptions.SectionName))
                .Configure(options =>
                {
                    var bootstrapServers = configuration.GetConnectionString("kafka");
                    if (!string.IsNullOrWhiteSpace(bootstrapServers))
                        options.BootstrapServers = bootstrapServers;
                })
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, KafkaTopicInitializer>());
        }
    }

    // librdkafka writes its own log lines to stderr by default; they go to the application logs instead.
    private static void LogKafka(ILogger logger,
        LogMessage message)
    {
        var level = message.Level switch
        {
            SyslogLevel.Emergency or SyslogLevel.Alert or SyslogLevel.Critical or SyslogLevel.Error => LogLevel.Error,
            SyslogLevel.Warning => LogLevel.Warning,
            SyslogLevel.Notice or SyslogLevel.Info => LogLevel.Information,
            _ => LogLevel.Debug
        };

        logger.Log(level, "Kafka {Facility}: {Message}", message.Facility, message.Message);
    }
}
