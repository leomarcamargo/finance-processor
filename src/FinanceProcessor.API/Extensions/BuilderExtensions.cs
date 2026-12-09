using FinanceProcessor.Application;
using FinanceProcessor.Infrastructure.CrossCutting.Kafka;
using FinanceProcessor.Infrastructure.Data;
using FinanceProcessor.ServiceDefaults;
using FinanceProcessor.Infrastructure.CrossCutting.StorageAccount;
using Asp.Versioning;
using System.Text.Json.Serialization;
using FinanceProcessor.API.Observability;
using FinanceProcessor.API.Outbox;
using FinanceProcessor.Infrastructure.Data.Contexts;
using OpenTelemetry.Metrics;
using FinanceProcessor.Infrastructure.Core.Correlation;
using Microsoft.OpenApi;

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
                Description = "REST API that validates and imports CNAB files and serves the imported financial transactions.",
                Contact = new OpenApiContact
                {
                    Name = "Finance Processor",
                    Url = new Uri("https://github.com/leomarcamargo/finance-processor")
                }
            });

            var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }
        });

        builder.Services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        builder.Services.AddApplicationServices();
        builder.Services.AddStorageAccountServices();
        builder.Services.AddKafkaProducer(builder.Configuration);
        builder.Services.AddDataServices(builder.Configuration);

        // Correlation id of the current request (see CorrelationIdMiddleware).
        builder.Services.AddScoped<ICorrelationContext, CorrelationContext>();

        // Transactional outbox: the upload row records whether its import request reached Kafka.
        builder.Services.AddOptions<OutboxOptions>()
            .BindConfiguration(OutboxOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        builder.Services.AddScoped<ImportRequestPublisher>();
        builder.Services.AddHostedService<PendingImportRequestsPublisher>();

        // Readiness: the API is useful only when it can reach the database and Kafka (the blob client registers its own check).
        builder.Services.AddHealthChecks()
            .AddDbContextCheck<FinanceProcessorContext>("database")
            .AddCheck<KafkaHealthCheck>("kafka");

        builder.Services.AddSingleton<UploadMetrics>();
        builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics => metrics.AddMeter(UploadMetrics.MeterName));

        return builder;
    }
}