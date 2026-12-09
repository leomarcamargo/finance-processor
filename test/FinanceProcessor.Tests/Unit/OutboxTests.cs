using FinanceProcessor.API.Outbox;
using FinanceProcessor.Infrastructure.Core.Messaging;
using FinanceProcessor.Infrastructure.Core.Messaging.Messages;
using FinanceProcessor.Tests.Fakes;
using Microsoft.Extensions.Options;

namespace FinanceProcessor.Tests.Unit;

/// <summary>The outbox of the API: an upload whose import request did not reach Kafka is published again later.</summary>
[Trait("Category", "Unit")]
public sealed class OutboxTests : IAsyncDisposable
{
    private readonly InMemoryStorageProvider _storage = new();
    private readonly FakeMessagingProvider _messaging = new();
    private readonly ServiceProvider _services;
    private readonly OutboxOptions _options = new() { GracePeriod = TimeSpan.FromMinutes(1), BatchSize = 10 };

    public OutboxTests()
    {
        _services = TestServices.Build(_storage, services =>
        {
            services.AddSingleton<IMessagingProvider>(_messaging);
            services.AddScoped<ImportRequestPublisher>();
            services.AddSingleton(Options.Create(_options));
            services.AddSingleton<PendingImportRequestsPublisher>();
        });
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private PendingImportRequestsPublisher Publisher => _services.GetRequiredService<PendingImportRequestsPublisher>();

    [Fact]
    public async Task PendingRequest_IsPublishedWithItsCorrelationIdAndKey()
    {
        var upload = await TestServices.SeedUploadAsync(_services, _storage, CnabSamples.UniqueFile().Content, "upload-correlation");

        var published = await Publisher.PublishPendingAsync(_options, Token);

        Assert.Equal(1, published);
        var message = Assert.Single(_messaging.Published);
        Assert.Equal(TopicName.ImportData, message.Topic);
        Assert.Equal(upload.Id.ToString(), message.Key);
        Assert.Equal(new ImportDataMessage(upload.Id), message.Message);
        Assert.Equal("upload-correlation", message.Headers[MessageHeaders.CorrelationId]);
        Assert.NotNull((await TestServices.ReloadAsync(_services, upload.Id)).PublishedAt);
    }

    [Fact]
    public async Task PendingRequest_StaysPendingWhileKafkaIsDownAndIsPublishedWhenItReturns()
    {
        var upload = await TestServices.SeedUploadAsync(_services, _storage, CnabSamples.UniqueFile().Content);

        _messaging.IsAvailable = false;
        Assert.Equal(0, await Publisher.PublishPendingAsync(_options, Token));
        Assert.Null((await TestServices.ReloadAsync(_services, upload.Id)).PublishedAt);

        _messaging.IsAvailable = true;
        Assert.Equal(1, await Publisher.PublishPendingAsync(_options, Token));
        Assert.NotNull((await TestServices.ReloadAsync(_services, upload.Id)).PublishedAt);
    }

    [Fact]
    public async Task PublishedRequest_IsNotPublishedAgain()
    {
        await TestServices.SeedUploadAsync(_services, _storage, CnabSamples.UniqueFile().Content);

        await Publisher.PublishPendingAsync(_options, Token);
        await Publisher.PublishPendingAsync(_options, Token);

        Assert.Single(_messaging.Published);
    }

    [Fact]
    public async Task RecentUpload_IsLeftToTheRequestThatIsPublishingIt()
    {
        await TestServices.SeedUploadAsync(_services, _storage, CnabSamples.UniqueFile().Content);

        var published = await Publisher.PublishPendingAsync(new OutboxOptions { GracePeriod = TimeSpan.FromHours(1) }, Token);

        Assert.Equal(0, published);
    }

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();
}
