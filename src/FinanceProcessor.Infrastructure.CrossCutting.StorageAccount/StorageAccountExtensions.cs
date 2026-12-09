using Azure.Storage.Blobs;
using FinanceProcessor.Infrastructure.Core.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceProcessor.Infrastructure.CrossCutting.StorageAccount;

public static class StorageAccountExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the storage provider. It uses the <see cref="BlobServiceClient"/> already in the container (the
        /// Aspire integration registers one, with health checks and tracing) or creates one from the connection string.
        /// The client is thread-safe, so a single instance is shared.
        /// </summary>
        public IServiceCollection AddStorageAccountServices()
        {
            services.AddSingleton<IStorageProvider>(serviceProvider =>
            {
                var client = serviceProvider.GetService<BlobServiceClient>();
                if (client is null)
                {
                    var connectionString = serviceProvider.GetRequiredService<IConfiguration>().GetConnectionString("blobs")
                        ?? throw new InvalidOperationException("The connection string 'blobs' is not configured.");
                    client = new BlobServiceClient(connectionString);
                }

                return new StorageAccountProvider(client);
            });

            return services;
        }
    }
}
