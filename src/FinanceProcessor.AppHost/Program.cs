var builder = DistributedApplication.CreateBuilder(args);

var kafka = builder.AddKafka("kafka")
    .WithKafkaUI();

var sqlServer = builder.AddSqlServer("sql-server")
    .WithLifetime(ContainerLifetime.Persistent);

var database = sqlServer.AddDatabase("database");

var storage = builder.AddAzureStorage("storage")
    .RunAsEmulator(c => c.WithLifetime(ContainerLifetime.Persistent))
    .AddBlobs("blobs");

var api = builder.AddProject<Projects.FinanceProcessor_API>("api")
    .WithReference(kafka)
    .WithReference(database)
    .WithReference(storage)
    .WaitFor(database)
    .WaitFor(kafka);

builder.AddProject<Projects.FinanceProcessor_Web>("web")
    .WithReference(api)
    .WaitFor(api);

builder.AddProject<Projects.FinanceProcessor_Worker_DataImporter>("worker-data-importer")
    .WithReference(kafka)
    .WithReference(database)
    .WithReference(storage)
    .WaitFor(database)
    .WaitFor(kafka);

builder.Build().Run();
