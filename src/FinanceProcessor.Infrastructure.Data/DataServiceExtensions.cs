using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using FinanceProcessor.Domain.Repositories;
using FinanceProcessor.Infrastructure.Data.Contexts;
using FinanceProcessor.Infrastructure.Data.Repositories;

namespace FinanceProcessor.Infrastructure.Data;

public static class DataServiceExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddDataServices(IConfiguration configuration,
            ServiceLifetime serviceLifetime = ServiceLifetime.Singleton)
        {
            var connectionString = configuration.GetConnectionString("database");
            services.AddDbContext<FinanceProcessorContext>(options => options.UseSqlServer(connectionString), serviceLifetime);

            services.AddRepositories(serviceLifetime);
            return services;
        }

        private IServiceCollection AddRepositories(ServiceLifetime serviceLifetime = ServiceLifetime.Singleton)
        {
            switch (serviceLifetime)
            {
                case ServiceLifetime.Transient:
                    services.AddTransient<IFileUploadRepository, FileUploadRepository>();
                    services.AddTransient<ITransactionRepository, TransactionRepository>();
                    break;
                case ServiceLifetime.Scoped:
                    services.AddScoped<IFileUploadRepository, FileUploadRepository>();
                    services.AddScoped<ITransactionRepository, TransactionRepository>();
                    break;
                default:
                    services.AddSingleton<IFileUploadRepository, FileUploadRepository>();
                    services.AddSingleton<ITransactionRepository, TransactionRepository>();
                    break;
            }

            return services;
        }
    }
}