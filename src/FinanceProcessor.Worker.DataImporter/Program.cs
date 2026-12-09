using FinanceProcessor.Application;
using FinanceProcessor.Infrastructure.CrossCutting.Kafka;
using FinanceProcessor.Infrastructure.CrossCutting.StorageAccount;
using FinanceProcessor.Infrastructure.Data;
using FinanceProcessor.ServiceDefaults;
using FinanceProcessor.Worker.DataImporter;
using FinanceProcessor.Worker.DataImporter.Importing;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

var builder = Host.CreateApplicationBuilder(args);

builder.ValidateServiceLifetimes();
builder.ConfigureOpenTelemetry();
builder.Services.AddOpenTelemetry()
    .WithTracing(tracing => tracing.AddSource(ImportTelemetry.ActivitySourceName))
    .WithMetrics(metrics => metrics.AddMeter(ImportMetrics.MeterName));

builder.Services.AddApplicationServices();
builder.Services.AddDataServices(builder.Configuration);
builder.Services.AddStorageAccountServices();
builder.Services.AddKafkaConsumer(builder.Configuration, "finance-processor-data-importer");

builder.Services.AddOptions<ImportOptions>()
    .BindConfiguration(ImportOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();
builder.Services.AddScoped<FileImporter>();
builder.Services.AddSingleton<ImportMetrics>();
builder.Services.AddSingleton<ImportMessageProcessor>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
