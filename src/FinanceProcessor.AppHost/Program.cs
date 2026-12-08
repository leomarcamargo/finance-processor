var builder = DistributedApplication.CreateBuilder(args);

// Infrastructure
var kafka = builder.AddKafka("kafka")
    .WithKafkaUI();

var sqlServer = builder.AddSqlServer("sql-server")
    .WithLifetime(ContainerLifetime.Persistent);

var database = sqlServer.AddDatabase("database");

var storage = builder.AddAzureStorage("storage")
    .RunAsEmulator(emulator => emulator.WithLifetime(ContainerLifetime.Persistent))
    .AddBlobs("blobs");

// Applications
var api = builder.AddDotnetProject("api", "../FinanceProcessor.API/FinanceProcessor.API.csproj")
    .WithReference(kafka)
    .WithReference(database)
    .WithReference(storage)
    .WaitFor(database)
    .WaitFor(kafka)
    .WaitFor(storage);

builder.AddDotnetProject("web", "../FinanceProcessor.Web/FinanceProcessor.Web.csproj")
    .WithReference(api)
    .WaitFor(api)
    .WithExternalHttpEndpoints();

builder.AddDotnetProject("worker-data-importer", "../FinanceProcessor.Worker.DataImporter/FinanceProcessor.Worker.DataImporter.csproj")
    .WithReference(kafka)
    .WithReference(database)
    .WithReference(storage)
    .WaitFor(database)
    .WaitFor(kafka)
    .WaitFor(storage);

builder.Build().Run();
