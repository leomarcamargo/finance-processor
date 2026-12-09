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
    .WithHttpHealthCheck("/health")
    .WithReference(kafka)
    .WithReference(database)
    .WithReference(storage)
    .WaitFor(database)
    .WaitFor(kafka)
    .WaitFor(storage);

builder.AddDotnetProject("web", "../FinanceProcessor.Web/FinanceProcessor.Web.csproj")
    .WithHttpHealthCheck("/health")
    .WithReference(api)
    .WaitFor(api)
    .WithExternalHttpEndpoints();

builder.AddDotnetProject("worker-data-importer", "../FinanceProcessor.Worker.DataImporter/FinanceProcessor.Worker.DataImporter.csproj")
    .WithReference(kafka)
    .WithReference(database)
    .WithReference(storage)
    .WaitFor(database)
    .WaitFor(kafka)
    .WaitFor(storage)
    // The API applies the database migrations on startup.
    .WaitFor(api);

builder.Build().Run();
