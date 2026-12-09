using System.Net;
using FinanceProcessor.ServiceDefaults;
using FinanceProcessor.Web.ApiClients;
using Microsoft.Extensions.Hosting;

namespace FinanceProcessor.Tests.Unit;

/// <summary>The resilience of the service defaults: safe requests are retried, uploads are never sent twice.</summary>
[Trait("Category", "Unit")]
public sealed class HttpResilienceTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Upload_IsNotRetriedWhenTheApiFails()
    {
        var (client, handler) = CreateClient(HttpStatusCode.ServiceUnavailable);
        using var file = new MemoryStream(CnabSamples.UniqueFile().Content);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.UploadFileAsync(file, "file.txt", Token));

        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task Read_IsRetriedWhenTheApiFails()
    {
        var (client, handler) = CreateClient(HttpStatusCode.ServiceUnavailable);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetDashboardStatsAsync(Token));

        Assert.True(handler.Calls > 1);
    }

    [Fact]
    public async Task EveryCall_CarriesACorrelationId()
    {
        var (client, handler) = CreateClient(HttpStatusCode.NotFound);

        await client.GetFileAsync(Guid.NewGuid(), Token);

        Assert.Matches("^[0-9a-f]{32}$", handler.CorrelationIds.Single());
    }

    private static (ApiClient Client, StubHandler Handler) CreateClient(HttpStatusCode status)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.AddServiceDefaults();

        var handler = new StubHandler(status);
        builder.Services.AddTransient<FinanceProcessor.Web.Handlers.CorrelationIdHandler>();
        builder.Services.AddHttpClient<ApiClient>(client => client.BaseAddress = new Uri("http://localhost"))
            .AddHttpMessageHandler<FinanceProcessor.Web.Handlers.CorrelationIdHandler>()
            .ConfigurePrimaryHttpMessageHandler(() => handler);

        var services = builder.Build().Services;
        return (services.GetRequiredService<ApiClient>(), handler);
    }

    private sealed class StubHandler(HttpStatusCode status) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        public List<string> CorrelationIds { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Calls++;

            if (request.Headers.TryGetValues(FinanceProcessor.Web.Handlers.CorrelationIdHandler.HeaderName, out var values))
                CorrelationIds.AddRange(values);

            return Task.FromResult(new HttpResponseMessage(status));
        }
    }
}
