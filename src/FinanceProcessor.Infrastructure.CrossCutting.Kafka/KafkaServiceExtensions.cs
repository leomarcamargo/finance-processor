using Confluent.Kafka;
using FinanceProcessor.Infrastructure.Core.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FinanceProcessor.Infrastructure.CrossCutting.Kafka;

public static class KafkaServiceExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddKafkaServices(IConfiguration configuration,
            string consumerGroupId)
        {
            services.AddSingleton<IMessagingProvider, KafkaMessagingProvider>();

            var bootstrapServers = configuration.GetConnectionString("kafka");
            if (string.IsNullOrEmpty(bootstrapServers))
                throw new InvalidOperationException("Kafka bootstrap servers not configured");

            services.Configure<KafkaOptions>(options =>
            {
                options.BootstrapServers = bootstrapServers;
            });

            services.AddSingleton<IProducer<string, string>>(service =>
            {
                var settings = service.GetRequiredService<IOptions<KafkaOptions>>().Value;
                var config = new ProducerConfig { BootstrapServers = settings.BootstrapServers };
                return new ProducerBuilder<string, string>(config).Build();
            });

            services.AddSingleton<IConsumer<string, string>>(service =>
            {
                var settings = service.GetRequiredService<IOptions<KafkaOptions>>().Value;
                var config = new ConsumerConfig
                {
                    BootstrapServers = settings.BootstrapServers,
                    GroupId = consumerGroupId,
                    AutoOffsetReset = AutoOffsetReset.Earliest,
                    AllowAutoCreateTopics = true,
                };
                return new ConsumerBuilder<string, string>(config).Build();
            });

            return services;
        }
    }
}