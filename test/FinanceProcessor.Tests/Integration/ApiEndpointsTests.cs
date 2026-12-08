using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using FinanceProcessor.Application.DTOs;

namespace FinanceProcessor.Tests.Integration;

[Collection(DistributedApplicationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ApiEndpointsTests(DistributedApplicationFixture fixture)
{
    private readonly HttpClient _client = fixture.ApiClient;

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/api/v1/transactions")]
    [InlineData("/api/v1/transactions?page=1&pageSize=10")]
    [InlineData("/api/v1/file-upload")]
    [InlineData("/api/v1/file-upload?page=1&pageSize=10")]
    public async Task ListEndpoints_ReturnOk(string url)
    {
        var response = await _client.GetAsync(url, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetTransactions_WithPageSizeAboveLimit_CapsPageSizeAt100()
    {
        var content = await _client.GetFromJsonAsync<PagedTransactionResponseDto>(
            "/api/v1/transactions?page=1&pageSize=1000", CancellationToken);

        Assert.NotNull(content);
        Assert.Equal(100, content.PageSize);
    }

    [Fact]
    public async Task GetDashboardStats_ReturnsValidStatistics()
    {
        var response = await _client.GetAsync("/api/v1/dashboard/stats", CancellationToken);
        var content = await response.Content.ReadFromJsonAsync<DashboardStatsDto>(CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(content);
        Assert.True(content.TotalFiles >= 0);
        Assert.True(content.TotalTransactions >= 0);
    }

    [Fact]
    public async Task GetDashboardStats_ResponseContainsRequiredFields()
    {
        var content = await _client.GetStringAsync("/api/v1/dashboard/stats", CancellationToken);

        Assert.Contains("totalFiles", content);
        Assert.Contains("totalTransactions", content);
        Assert.Contains("totalAmount", content);
        Assert.Contains("lastUploadDate", content);
    }

    [Fact]
    public async Task GetFileUploadStatus_WithInvalidId_ReturnsBadRequestOrNotFound()
    {
        var response = await _client.GetAsync("/api/v1/file-upload/status/invalid-guid", CancellationToken);

        // The route constraint rejects an id that is not a GUID, so the route does not match.
        Assert.True(response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetFileUploadStatus_WithUnknownId_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/api/v1/file-upload/status/{Guid.NewGuid()}", CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UploadFile_WithInvalidContent_ReturnsBadRequestWithProblemDetails()
    {
        using var form = CreateForm("invalid.txt", "this is not a CNAB line");

        var response = await _client.PostAsync("/api/v1/file-upload/upload", form, CancellationToken);
        var body = await response.Content.ReadAsStringAsync(CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("File Validation Error", body);
    }

    [Fact]
    public async Task UploadFile_WithWrongExtension_ReturnsBadRequest()
    {
        using var form = CreateForm("transactions.csv", CnabSamples.ValidLine);

        var response = await _client.PostAsync("/api/v1/file-upload/upload", form, CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UploadFile_WithValidContent_ReturnsOkAndCanBeQueried()
    {
        using var form = CreateForm("valid.txt", CnabSamples.ValidLine);

        var response = await _client.PostAsync("/api/v1/file-upload/upload", form, CancellationToken);
        var upload = await response.Content.ReadFromJsonAsync<FileUploadResponseDto>(CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(upload);
        Assert.Equal("valid.txt", upload.FileName);

        var details = await _client.GetFromJsonAsync<FileUploadDetailsDto>(
            $"/api/v1/file-upload/status/{upload.FileUploadId}", CancellationToken);

        Assert.NotNull(details);
        Assert.Equal(upload.FileUploadId, details.FileUploadId);
        Assert.Equal(64, details.FileHash.Length);
    }

    private static MultipartFormDataContent CreateForm(string fileName, string content)
    {
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");

        return new MultipartFormDataContent { { file, "file", fileName } };
    }
}
