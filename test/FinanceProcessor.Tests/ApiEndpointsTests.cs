using System.Net.Http.Json;
using FinanceProcessor.Application.DTOs;

namespace FinanceProcessor.Tests;

[TestClass]
public class ApiEndpointsTests
{
    private static Aspire.Hosting.DistributedApplication? _distributedApplication;
    private static HttpClient? _apiClient;

    [ClassInitialize]
    public static async Task ClassSetup(TestContext context)
    {
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.FinanceProcessor_AppHost>();

        appHost.Services.ConfigureHttpClientDefaults(clientBuilder =>
        {
            clientBuilder.AddStandardResilienceHandler();
        });

        _distributedApplication = await appHost.BuildAsync();
        await _distributedApplication.StartAsync();

        await _distributedApplication.ResourceNotifications
            .WaitForResourceHealthyAsync("api")
            .WaitAsync(TimeSpan.FromSeconds(30));

        _apiClient = _distributedApplication.CreateHttpClient("api");
    }

    [ClassCleanup]
    public static async Task ClassCleanup()
    {
        if (_distributedApplication != null)
        {
            await _distributedApplication.StopAsync();
            await _distributedApplication.DisposeAsync();
        }
    }

    [TestMethod]
    public async Task GetTransactions_WithDefaultPage_ReturnsOk()
    {
        // Arrange
        var httpClient = _apiClient!;

        // Act
        var response = await httpClient.GetAsync("/api/v1/transactions");

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task GetTransactions_WithPagination_ReturnsOk()
    {
        // Arrange
        var httpClient = _apiClient!;

        // Act
        var response = await httpClient.GetAsync("/api/v1/transactions?page=1&pageSize=10");

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task GetFileUploads_WithDefaultPage_ReturnsOk()
    {
        // Arrange
        var httpClient = _apiClient!;

        // Act
        var response = await httpClient.GetAsync("/api/v1/file-upload");

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task GetFileUploads_WithPagination_ReturnsOk()
    {
        // Arrange
        var httpClient = _apiClient!;

        // Act
        var response = await httpClient.GetAsync("/api/v1/file-upload?page=1&pageSize=10");

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task GetDashboardStats_ReturnsValidJson()
    {
        // Arrange
        var httpClient = _apiClient!;

        // Act
        var response = await httpClient.GetAsync("/api/v1/dashboard/stats");
        var content = await response.Content.ReadFromJsonAsync<DashboardStatsDto>();

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsNotNull(content);
        Assert.IsTrue(content.TotalFiles >= 0);
        Assert.IsTrue(content.TotalTransactions >= 0);
    }

    [TestMethod]
    public async Task GetDashboardStats_ResponseContainsRequiredFields()
    {
        // Arrange
        var httpClient = _apiClient!;

        // Act
        var response = await httpClient.GetAsync("/api/v1/dashboard/stats");
        var content = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsTrue(content.Contains("totalFiles"));
        Assert.IsTrue(content.Contains("totalTransactions"));
        Assert.IsTrue(content.Contains("totalAmount"));
        Assert.IsTrue(content.Contains("lastUploadDate"));
    }

    [TestMethod]
    public async Task GetFileUploadStatus_WithInvalidId_ReturnsNotFound()
    {
        // Arrange
        var httpClient = _apiClient!;

        // Act
        var response = await httpClient.GetAsync("/api/v1/file-upload/status/invalid-guid");

        // Assert
        // Retorna 404 quando o formato é inválido ou ID não existe
        Assert.IsTrue(response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task GetFileUploadStatus_WithValidGuidFormat_ReturnsOkOrNotFound()
    {
        // Arrange
        var httpClient = _apiClient!;
        var validGuid = Guid.NewGuid();

        // Act
        var response = await httpClient.GetAsync($"/api/v1/file-upload/status/{validGuid}");

        // Assert
        // Deve retornar 200 OK (se existe) ou 404 NotFound (se não existe)
        Assert.IsTrue(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task ApiRespondsWithJsonContentType()
    {
        // Arrange
        var httpClient = _apiClient!;

        // Act
        var response = await httpClient.GetAsync("/api/v1/dashboard/stats");

        // Assert
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsNotNull(response.Content.Headers.ContentType);
        Assert.IsTrue(response.Content.Headers.ContentType?.MediaType?.Contains("application/json") ?? false);
    }
}