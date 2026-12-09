using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Confluent.Kafka;
using FinanceProcessor.Contracts.Dashboard;
using FinanceProcessor.Contracts.FileUploads;
using FinanceProcessor.Contracts.Transactions;
using FinanceProcessor.Infrastructure.Core.Messaging;
using FinanceProcessor.Infrastructure.Core.Messaging.Messages;

namespace FinanceProcessor.Tests.Integration;

/// <summary>
/// Runs against the whole distributed application started by Aspire: API, worker, SQL Server, Kafka, and Azurite.
/// Every test uploads content of its own, so the tests never collide on the duplicate-file rule.
/// </summary>
[Collection(DistributedApplicationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ApiEndpointsTests(DistributedApplicationFixture fixture)
{
    private static readonly TimeSpan ImportTimeout = TimeSpan.FromSeconds(60);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client = fixture.ApiClient;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/api/v1/transactions")]
    [InlineData("/api/v1/transactions?page=1&pageSize=10")]
    [InlineData("/api/v1/files")]
    [InlineData("/api/v1/files?page=1&pageSize=100")]
    public async Task ListEndpoints_ReturnOk(string url)
    {
        var response = await _client.GetAsync(url, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/transactions?page=0")]
    [InlineData("/api/v1/transactions?page=2147483647&pageSize=100")]
    [InlineData("/api/v1/transactions?pageSize=1000")]
    [InlineData("/api/v1/files?pageSize=0")]
    public async Task ListEndpoints_WithPageOutOfRange_ReturnBadRequest(string url)
    {
        var response = await _client.GetAsync(url, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetDashboardStats_ReturnsValidStatistics()
    {
        var content = await _client.GetFromJsonAsync<DashboardStatsDto>("/api/v1/dashboard/stats", CancellationToken);

        Assert.NotNull(content);
        Assert.True(content.TotalFiles >= 0);
        Assert.True(content.TotalTransactions >= 0);
    }

    [Fact]
    public async Task GetFileUploadStatus_WithUnknownId_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/v1/files/{Guid.NewGuid()}", CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UploadFile_WithInvalidContent_ReturnsBadRequestWithTheInvalidLines()
    {
        var response = await UploadAsync("invalid.txt", Encoding.UTF8.GetBytes("this is not a CNAB line"));
        var body = await response.Content.ReadAsStringAsync(CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("File Validation Error", body);
        Assert.Contains("LineLength", body);
    }

    [Fact]
    public async Task UploadFile_WithManyInvalidLines_ReturnsTheFirstErrorsWithoutTheContentOfTheLines()
    {
        var content = string.Join("\n", Enumerable.Range(0, 150).Select(_ => CnabSamples.Line(cpf: "ABCDEFGHIJK")));

        var response = await UploadAsync("many-errors.txt", Encoding.UTF8.GetBytes(content));
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(150, problem.GetProperty("totalErrors").GetInt32());
        Assert.Equal(100, problem.GetProperty("errors").GetArrayLength());
        Assert.DoesNotContain("lineContent", problem.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ABCDEFGHIJK", problem.GetProperty("errors")[0].GetProperty("message").GetString());
    }

    [Fact]
    public async Task Transactions_HaveTheirTypeByNameAndTheLineTheyCameFrom()
    {
        var (content, _, _) = CnabSamples.UniqueFile(2);
        var accepted = await (await UploadAsync("traceable.txt", content)).Content.ReadFromJsonAsync<FileUploadResponseDto>(JsonOptions, CancellationToken);
        await WaitForFinalStatusAsync(accepted!.FileUploadId);

        var page = await _client.GetFromJsonAsync<JsonElement>($"/api/v1/transactions?fileId={accepted.FileUploadId}", CancellationToken);
        var items = page.GetProperty("items").EnumerateArray()
            .OrderBy(item => item.GetProperty("lineNumber").GetInt32())
            .ToList();

        Assert.Equal(2, items.Count);
        Assert.Equal([1, 2], items.Select(item => item.GetProperty("lineNumber").GetInt32()));
        Assert.Equal(["Debit", "BankSlip"], items.Select(item => item.GetProperty("type").GetString()));
        Assert.All(items, item => Assert.Equal(accepted.FileUploadId, item.GetProperty("fileUploadId").GetGuid()));
    }

    [Fact]
    public async Task Transactions_FilteredByFile_HaveTheTotalOfThatFile()
    {
        var (content, lineCount, netAmount) = CnabSamples.UniqueFile();
        var accepted = await (await UploadAsync("filtered.txt", content)).Content.ReadFromJsonAsync<FileUploadResponseDto>(JsonOptions, CancellationToken);
        await WaitForFinalStatusAsync(accepted!.FileUploadId);

        var page = await _client.GetFromJsonAsync<PagedTransactionResponseDto>(
            $"/api/v1/transactions?fileId={accepted.FileUploadId}&pageSize=100", JsonOptions, CancellationToken);

        Assert.NotNull(page);
        Assert.Equal(lineCount, page.TotalItems);
        Assert.Equal(netAmount, page.TotalAmount);
    }

    [Fact]
    public async Task Dates_AreReturnedWithTheirOffset()
    {
        var response = await UploadAsync("dated.txt", CnabSamples.UniqueFile().Content);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);

        Assert.Matches("(Z|[+-][0-9]{2}:[0-9]{2})$", body.GetProperty("uploadedAt").GetString());
    }

    [Fact]
    public async Task Health_ReportsHealthyWhenTheDatabaseAndKafkaAreReachable()
    {
        var response = await _client.GetAsync("/health", CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(CancellationToken));
    }

    public static TheoryData<string> InvalidFileNames => ["transactions.csv", new string('a', 300) + ".txt"];

    [Theory]
    [MemberData(nameof(InvalidFileNames))]
    public async Task UploadFile_WithInvalidName_ReturnsBadRequest(string fileName)
    {
        var response = await UploadAsync(fileName, CnabSamples.UniqueFile().Content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UploadFile_IsAcceptedAndImportedWithTheExpectedTotals()
    {
        var (content, lineCount, netAmount) = CnabSamples.UniqueFile();

        var response = await UploadAsync("valid.txt", content);
        var accepted = await response.Content.ReadFromJsonAsync<FileUploadResponseDto>(JsonOptions, CancellationToken);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotNull(accepted);
        Assert.Equal(FileUploadStatus.Pending, accepted.Status);
        Assert.Equal($"/api/v1/files/{accepted.FileUploadId}", response.Headers.Location?.OriginalString);

        var imported = await WaitForFinalStatusAsync(accepted.FileUploadId);

        Assert.Equal(FileUploadStatus.Imported, imported.Status);
        Assert.Equal(lineCount, imported.TransactionCount);
        Assert.Equal(netAmount, imported.NetAmount);
        Assert.Equal(64, imported.FileHash.Length);
    }

    [Fact]
    public async Task UploadFile_TwiceWithTheSameContent_ReturnsConflictWithTheFirstUpload()
    {
        var (content, _, _) = CnabSamples.UniqueFile();

        var first = await (await UploadAsync("first.txt", content)).Content.ReadFromJsonAsync<FileUploadResponseDto>(JsonOptions, CancellationToken);
        var second = await UploadAsync("second.txt", content);
        var problem = await second.Content.ReadFromJsonAsync<JsonElement>(CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(first!.FileUploadId, problem.GetProperty("existingFileUploadId").GetGuid());
    }

    [Fact]
    public async Task UploadFile_KeepsTheCorrelationIdOfTheCaller()
    {
        var correlationId = $"test-{Guid.NewGuid():N}";

        var response = await UploadAsync("correlated.txt", CnabSamples.UniqueFile().Content, correlationId);
        var accepted = await response.Content.ReadFromJsonAsync<FileUploadResponseDto>(JsonOptions, CancellationToken);

        Assert.Equal(correlationId, response.Headers.GetValues("x-correlation-id").Single());
        Assert.Equal(correlationId, (await WaitForFinalStatusAsync(accepted!.FileUploadId)).CorrelationId);
    }

    [Fact]
    public async Task ImportRequest_DeliveredAgain_DoesNotImportTheFileTwice()
    {
        var (content, lineCount, _) = CnabSamples.UniqueFile();
        var accepted = await (await UploadAsync("redelivered.txt", content)).Content.ReadFromJsonAsync<FileUploadResponseDto>(JsonOptions, CancellationToken);
        await WaitForFinalStatusAsync(accepted!.FileUploadId);
        var before = await GetStatsAsync();

        // The same import request, as Kafka would deliver it again after a crash before the offset commit.
        await ProduceImportRequestAsync(accepted.FileUploadId);
        await ProduceImportRequestAsync(accepted.FileUploadId);
        await Task.Delay(TimeSpan.FromSeconds(5), CancellationToken);

        var after = await GetStatsAsync();
        var upload = await WaitForFinalStatusAsync(accepted.FileUploadId);
        Assert.Equal(before.TotalTransactions, after.TotalTransactions);
        Assert.Equal(before.TotalAmount, after.TotalAmount);
        Assert.Equal(lineCount, upload.TransactionCount);
    }

    private async Task<HttpResponseMessage> UploadAsync(string fileName,
        byte[] content,
        string? correlationId = null)
    {
        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/files")
        {
            Content = new MultipartFormDataContent { { file, "file", fileName } }
        };

        if (correlationId is not null)
            request.Headers.Add("x-correlation-id", correlationId);

        return await _client.SendAsync(request, CancellationToken);
    }

    private async Task<FileUploadDetailsDto> WaitForFinalStatusAsync(Guid fileUploadId)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
        timeout.CancelAfter(ImportTimeout);

        while (true)
        {
            var upload = await _client.GetFromJsonAsync<FileUploadDetailsDto>(
                $"/api/v1/files/{fileUploadId}", JsonOptions, timeout.Token);

            if (upload!.Status is FileUploadStatus.Imported or FileUploadStatus.Failed)
                return upload;

            await Task.Delay(TimeSpan.FromMilliseconds(500), timeout.Token);
        }
    }

    private async Task<DashboardStatsDto> GetStatsAsync() =>
        (await _client.GetFromJsonAsync<DashboardStatsDto>("/api/v1/dashboard/stats", CancellationToken))!;

    private async Task ProduceImportRequestAsync(Guid fileUploadId)
    {
        var bootstrapServers = await fixture.Application.GetConnectionStringAsync("kafka", CancellationToken);
        using var producer = new ProducerBuilder<string, string>(new ProducerConfig { BootstrapServers = bootstrapServers }).Build();

        await producer.ProduceAsync(TopicName.ImportData, new Message<string, string>
        {
            Key = fileUploadId.ToString(),
            Value = JsonSerializer.Serialize(new ImportDataMessage(fileUploadId), MessagingJson.Options)
        }, CancellationToken);
    }
}
