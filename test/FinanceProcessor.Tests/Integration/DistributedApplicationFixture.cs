using Microsoft.Extensions.Http.Resilience;
using Aspire.Hosting;
using Microsoft.Extensions.Logging;

namespace FinanceProcessor.Tests.Integration;

/// <summary>
/// Starts the whole distributed application (API, worker, web, SQL Server, Kafka, and Azurite) once for every test
/// class that uses it, and gives an <see cref="HttpClient"/> for the API. Docker must be running.
/// </summary>
public sealed class DistributedApplicationFixture : IAsyncLifetime
{
    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(3);

    private DistributedApplication? _application;

    public HttpClient ApiClient { get; private set; } = default!;

    public DistributedApplication Application => _application ?? throw new InvalidOperationException("The application is not started.");

    public async ValueTask InitializeAsync()
    {
        using var cancellation = new CancellationTokenSource(StartupTimeout);

        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.FinanceProcessor_AppHost>(cancellation.Token);

        appHost.Services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Warning));
        // An upload must never be sent twice by the test client either, or the duplicate-file rule would hide a bug.
        appHost.Services.ConfigureHttpClientDefaults(clientBuilder => clientBuilder.AddStandardResilienceHandler(options => options.Retry.DisableForUnsafeHttpMethods()));

        _application = await appHost.BuildAsync(cancellation.Token);
        await _application.StartAsync(cancellation.Token);

        await _application.ResourceNotifications.WaitForResourceHealthyAsync("api", cancellation.Token);
        await _application.ResourceNotifications.WaitForResourceAsync("worker-data-importer", KnownResourceStates.Running, cancellation.Token);

        ApiClient = _application.CreateHttpClient("api");
    }

    public async ValueTask DisposeAsync()
    {
        ApiClient?.Dispose();

        if (_application is not null)
        {
            await _application.StopAsync();
            await _application.DisposeAsync();
        }
    }
}

[CollectionDefinition(Name)]
public sealed class DistributedApplicationCollection : ICollectionFixture<DistributedApplicationFixture>
{
    public const string Name = "Distributed application";
}
