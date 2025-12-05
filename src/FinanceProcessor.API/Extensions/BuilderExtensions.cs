using FinanceProcessor.Application;
using FinanceProcessor.Infrastructure.CrossCutting.Kafka;
using FinanceProcessor.Infrastructure.Data;
using FinanceProcessor.ServiceDefaults;
using FinanceProcessor.Infrastructure.CrossCutting.StorageAccount;
using Asp.Versioning;
using Microsoft.OpenApi.Models;

namespace FinanceProcessor.API.Extensions;

public static class BuilderExtensions
{
    public static WebApplicationBuilder AddArchitectures(this WebApplicationBuilder builder)
    {
        // Add service defaults & Aspire components.
        builder.AddServiceDefaults();

        // Add Azure Blob Storage Service
        builder.AddAzureBlobServiceClient("blobs");

        // Add services to the container.
        builder.Services.AddProblemDetails();

        // Add API Versioning
        builder.Services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.ReportApiVersions = true;
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ApiVersionReader = ApiVersionReader.Combine(
                new UrlSegmentApiVersionReader(),
                new HeaderApiVersionReader("X-Api-Version")
            );
        }).AddApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'V";
            options.SubstituteApiVersionInUrl = true;
        });

        // Add Swagger
        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "FinanceProcessor API",
                Version = "v1",
                Description = "API REST para processamento de arquivos CNAB e gerenciamento de transações financeiras",
                Contact = new OpenApiContact
                {
                    Name = "FinanceProcessor",
                    Url = new Uri("https://github.com")
                }
            });

            var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }
        });

        // Add application services
        builder.Services.AddApplicationServices(ServiceLifetime.Scoped);

        // Add storage account services
        builder.Services.AddStorageAccountServices(ServiceLifetime.Scoped);

        // Add kafka services
        builder.Services.AddKafkaServices(builder.Configuration, "transactions-group");

        // Add data services
        builder.Services.AddDataServices(builder.Configuration, ServiceLifetime.Scoped);

        return builder;
    }
}