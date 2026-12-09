using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using FinanceProcessor.Domain.Enums;
using FinanceProcessor.Infrastructure.Core.Messaging;
using FinanceProcessor.Infrastructure.Core.Messaging.Messages;
using FinanceProcessor.Infrastructure.Core.Storage;
using FinanceProcessor.Tests.Fakes;
using FinanceProcessor.Worker.DataImporter.Importing;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Options;

namespace FinanceProcessor.Tests.Unit;

/// <summary>
/// The import of a file by the worker: the message processor, its retries, and the importer, each attempt in its own
/// service scope, over an in-memory database.
/// </summary>
[Trait("Category", "Unit")]
public sealed class FileImportTests : IAsyncDisposable
{
    private readonly InMemoryStorageProvider _storage = new();
    private readonly ServiceProvider _services;

    public FileImportTests()
    {
        _services = TestServices.Build(_storage, services =>
        {
            services.AddMetrics();
            services.AddSingleton<ImportMetrics>();
            services.AddScoped<FileImporter>();
            services.AddSingleton<ImportMessageProcessor>();
            services.AddSingleton(Options.Create(new ImportOptions
            {
                MaxAttempts = 3,
                InitialDelay = TimeSpan.FromMilliseconds(10),
                MaxDelay = TimeSpan.FromMilliseconds(50)
            }));
        });
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private ImportMessageProcessor Processor => _services.GetRequiredService<ImportMessageProcessor>();

    [Fact]
    public async Task Import_SavesEveryLineWithItsSignAndCompletesTheFile()
    {
        var (content, lineCount, netAmount) = CnabSamples.UniqueFile();
        var upload = await TestServices.SeedUploadAsync(_services, _storage, content);

        await Processor.ProcessAsync(Message(upload.Id), Token);

        var imported = await TestServices.ReloadAsync(_services, upload.Id);
        Assert.Equal(FileUploadStatus.Imported, imported.Status);
        Assert.Equal(lineCount, imported.TransactionCount);
        Assert.Equal(netAmount, imported.NetAmount);
        Assert.NotNull(imported.PublishedAt);

        var transactions = await TestServices.TransactionsOfAsync(_services, upload.Id);
        Assert.Equal(Enumerable.Range(1, lineCount), transactions.Select(t => t.LineNumber));
        Assert.Equal(netAmount, transactions.Sum(t => t.Amount));
        Assert.All(transactions.Where(t => !t.Type.IsIncome), t => Assert.True(t.Amount < 0));
    }

    [Fact]
    public async Task Import_RecordsTheOutcomeAndTheTransactionsInTheMetrics()
    {
        var (content, lineCount, _) = CnabSamples.UniqueFile();
        var upload = await TestServices.SeedUploadAsync(_services, _storage, content);
        var meterFactory = _services.GetRequiredService<IMeterFactory>();
        using var imports = new MetricCollector<long>(meterFactory, ImportMetrics.MeterName, "finance_processor.imports");
        using var transactions = new MetricCollector<long>(meterFactory, ImportMetrics.MeterName, "finance_processor.transactions.imported");

        await Processor.ProcessAsync(Message(upload.Id), Token);
        await Processor.ProcessAsync(Message(upload.Id), Token);

        Assert.Equal(["imported", "skipped"], imports.GetMeasurementSnapshot().Select(m => (string)m.Tags["outcome"]!));
        Assert.Equal(lineCount, transactions.GetMeasurementSnapshot().Sum(m => m.Value));
    }

    [Fact]
    public async Task Import_OfTheSameMessageTwice_ImportsTheFileOnce()
    {
        var (content, lineCount, _) = CnabSamples.UniqueFile();
        var upload = await TestServices.SeedUploadAsync(_services, _storage, content);

        await Processor.ProcessAsync(Message(upload.Id), Token);
        await Processor.ProcessAsync(Message(upload.Id), Token);

        Assert.Equal(lineCount, (await TestServices.TransactionsOfAsync(_services, upload.Id)).Count);
        Assert.Equal(1, _storage.DownloadAttempts);
    }

    [Fact]
    public async Task Import_RetriesATransientFailure()
    {
        var (content, lineCount, _) = CnabSamples.UniqueFile();
        var upload = await TestServices.SeedUploadAsync(_services, _storage, content);
        _storage.FailuresBeforeSuccess = 2;

        await Processor.ProcessAsync(Message(upload.Id), Token);

        Assert.Equal(3, _storage.DownloadAttempts);
        Assert.Equal(FileUploadStatus.Imported, (await TestServices.ReloadAsync(_services, upload.Id)).Status);
        Assert.Equal(lineCount, (await TestServices.TransactionsOfAsync(_services, upload.Id)).Count);
    }

    [Fact]
    public async Task Import_MarksTheFileAsFailedAfterTheLastAttempt()
    {
        var (content, _, _) = CnabSamples.UniqueFile();
        var upload = await TestServices.SeedUploadAsync(_services, _storage, content);
        _storage.FailuresBeforeSuccess = int.MaxValue;

        await Processor.ProcessAsync(Message(upload.Id), Token);

        var failed = await TestServices.ReloadAsync(_services, upload.Id);
        Assert.Equal(3, _storage.DownloadAttempts);
        Assert.Equal(FileUploadStatus.Failed, failed.Status);
        Assert.Contains("Storage is unavailable", failed.FailureReason);
        Assert.Empty(await TestServices.TransactionsOfAsync(_services, upload.Id));
    }

    [Fact]
    public async Task Import_OfAFailedFile_DoesNotLeakIntoTheNextFile()
    {
        // A failed attempt must not leave tracked changes behind for the next message.
        var (firstContent, _, _) = CnabSamples.UniqueFile();
        var (secondContent, secondLines, _) = CnabSamples.UniqueFile(4);
        var first = await TestServices.SeedUploadAsync(_services, _storage, firstContent);
        var second = await TestServices.SeedUploadAsync(_services, _storage, secondContent);

        _storage.FailuresBeforeSuccess = int.MaxValue;
        await Processor.ProcessAsync(Message(first.Id), Token);
        _storage.FailuresBeforeSuccess = 0;
        await Processor.ProcessAsync(Message(second.Id), Token);

        Assert.Empty(await TestServices.TransactionsOfAsync(_services, first.Id));
        Assert.Equal(secondLines, (await TestServices.TransactionsOfAsync(_services, second.Id)).Count);
    }

    [Fact]
    public async Task Import_OfAFileChangedInStorage_FailsWithoutRetrying()
    {
        var (content, _, _) = CnabSamples.UniqueFile();
        var upload = await TestServices.SeedUploadAsync(_services, _storage, content);
        _storage.Overwrite(upload.BlobPath, StorageContainers.CnabFiles, CnabSamples.UniqueFile().Content);

        await Processor.ProcessAsync(Message(upload.Id), Token);

        var failed = await TestServices.ReloadAsync(_services, upload.Id);
        Assert.Equal(1, _storage.DownloadAttempts);
        Assert.Equal(FileUploadStatus.Failed, failed.Status);
        Assert.Contains("SHA-256", failed.FailureReason);
    }

    [Fact]
    public async Task Import_OfAnInvalidFile_FailsWithoutRetrying()
    {
        var content = Encoding.UTF8.GetBytes(CnabSamples.ValidLine + "\ninvalid line");
        var upload = await TestServices.SeedUploadAsync(_services, _storage, content);

        await Processor.ProcessAsync(Message(upload.Id), Token);

        var failed = await TestServices.ReloadAsync(_services, upload.Id);
        Assert.Equal(1, _storage.DownloadAttempts);
        Assert.Equal(FileUploadStatus.Failed, failed.Status);
        Assert.Contains("line 2", failed.FailureReason);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"fileUploadId\":\"00000000-0000-0000-0000-000000000000\"}")]
    public async Task Import_OfAMalformedMessage_IsSkipped(string value)
    {
        var result = Message(Guid.NewGuid());
        result.Message.Value = value;

        await Processor.ProcessAsync(result, Token);

        Assert.Equal(0, _storage.DownloadAttempts);
    }

    [Fact]
    public async Task Import_OfAnUnknownUpload_IsSkipped()
    {
        await Processor.ProcessAsync(Message(Guid.NewGuid()), Token);

        Assert.Equal(0, _storage.DownloadAttempts);
    }

    private static ConsumeResult<string, string> Message(Guid fileUploadId) => new()
    {
        Topic = TopicName.ImportData,
        Partition = new Partition(0),
        Offset = new Offset(1),
        Message = new Message<string, string>
        {
            Key = fileUploadId.ToString(),
            Value = JsonSerializer.Serialize(new ImportDataMessage(fileUploadId), MessagingJson.Options),
            Headers = new Headers { { MessageHeaders.CorrelationId, Encoding.UTF8.GetBytes("test-correlation") } }
        }
    };

    public async ValueTask DisposeAsync() => await _services.DisposeAsync();
}
