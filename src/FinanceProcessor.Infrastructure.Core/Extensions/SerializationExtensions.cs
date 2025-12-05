using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FinanceProcessor.Infrastructure.Core.Extensions;

public static class SerializationExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddDefaultJsonSerializerOptions()
        {
            return services.AddSingleton(new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                Converters = { new JsonStringEnumConverter() }
            });
        }
    }
}