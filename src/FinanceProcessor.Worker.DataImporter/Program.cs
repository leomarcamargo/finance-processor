using FinanceProcessor.Application;
using FinanceProcessor.Infrastructure.Core.Extensions;
using FinanceProcessor.Infrastructure.CrossCutting.Kafka;
using FinanceProcessor.Infrastructure.CrossCutting.StorageAccount;
using FinanceProcessor.Infrastructure.Data;
using FinanceProcessor.ServiceDefaults;
using FinanceProcessor.Worker.DataImporter;

var builder = Host.CreateApplicationBuilder(args);

builder.ConfigureOpenTelemetry();

builder.Services.AddDataServices(builder.Configuration);
builder.Services.AddKafkaServices(builder.Configuration, "transactions-group");
builder.Services.AddStorageAccountServices();
builder.Services.AddApplicationServices();
builder.Services.AddDefaultJsonSerializerOptions();

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();