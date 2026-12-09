using FinanceProcessor.Application.Cnab;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FinanceProcessor.Application;

public static class ApplicationServiceExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddApplicationServices()
        {
            services.TryAddSingleton(TimeProvider.System);
            services.AddSingleton<ICnabService, CnabService>();

            return services;
        }
    }
}
