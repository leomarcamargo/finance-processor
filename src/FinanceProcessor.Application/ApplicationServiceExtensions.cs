using FinanceProcessor.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceProcessor.Application;

public static class ApplicationServiceExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddApplicationServices(ServiceLifetime serviceLifetime = ServiceLifetime.Singleton)
        {
            switch (serviceLifetime)
            {
                case ServiceLifetime.Transient:
                    services.AddTransient<ICnabService, CnabService>();
                    break;
                case ServiceLifetime.Scoped:
                    services.AddScoped<ICnabService, CnabService>();
                    break;
                default:
                    services.AddSingleton<ICnabService, CnabService>();
                    break;
            }

            return services;
        }
    }
}