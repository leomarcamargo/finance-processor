using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Domain.Repositories;
using FinanceProcessor.Infrastructure.Data.Contexts;
using FinanceProcessor.Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceProcessor.Infrastructure.Data;

public static class DataServiceExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the <see cref="FinanceProcessorContext"/>, the repositories, and the unit of work as scoped
        /// services: one context per request in the API and one per message in the worker.
        /// </summary>
        public IServiceCollection AddDataServices(IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("database")
                ?? throw new InvalidOperationException("The connection string 'database' is not configured.");

            services.AddDbContext<FinanceProcessorContext>(options => options.UseSqlServer(connectionString));

            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<IFileUploadRepository, FileUploadRepository>();
            services.AddScoped<ITransactionRepository, TransactionRepository>();

            return services;
        }
    }
}
