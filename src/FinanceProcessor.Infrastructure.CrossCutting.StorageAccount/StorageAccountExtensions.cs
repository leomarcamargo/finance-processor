using Azure.Storage.Blobs;
using FinanceProcessor.Infrastructure.Core.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceProcessor.Infrastructure.CrossCutting.StorageAccount;

public static class StorageAccountExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddStorageAccountServices(ServiceLifetime serviceLifetime = ServiceLifetime.Singleton)
        {

            switch (serviceLifetime)
            {
                case ServiceLifetime.Transient:
                    services.AddTransient<IStorageProvider>(sp =>
                    {
                        var configuration = sp.GetRequiredService<IConfiguration>();
                        var connectionString = configuration.GetConnectionString("blobs");
                        var blobServiceClient = new BlobServiceClient(connectionString);
                        return new StorageAccountProvider(blobServiceClient);
                    });
                    break;
                case ServiceLifetime.Scoped:
                    services.AddScoped<IStorageProvider>(sp =>
                    {
                        var configuration = sp.GetRequiredService<IConfiguration>();
                        var connectionString = configuration.GetConnectionString("blobs");
                        var blobServiceClient = new BlobServiceClient(connectionString);
                        return new StorageAccountProvider(blobServiceClient);
                    });
                    break;
                default:
                    services.AddSingleton<IStorageProvider>(sp =>
                    {
                        var configuration = sp.GetRequiredService<IConfiguration>();
                        var connectionString = configuration.GetConnectionString("blobs");
                        var blobServiceClient = new BlobServiceClient(connectionString);
                        return new StorageAccountProvider(blobServiceClient);
                    });
                    break;
            }

            return services;
        }
    }
}