namespace FinanceProcessor.Web.ApiClients;

using System.Text.Json;
using System.Text.Json.Serialization;
using FinanceProcessor.Application.DTOs;

public class ApiClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions DefaultJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<PagedTransactionResponseDto?> GetTransactionsAsync(
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var url = $"api/v1/transactions?page={page}&pageSize={pageSize}";
        var response = await httpClient.GetAsync(url, cancellationToken);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<PagedTransactionResponseDto>(json, DefaultJsonOptions);
    }

    public async Task<FileUploadDetailsDto?> GetFileUploadDetailsAsync(
        Guid uploadId,
        CancellationToken cancellationToken = default)
    {
        var response = await httpClient.GetAsync($"api/v1/file-upload/status/{uploadId}", cancellationToken);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<FileUploadDetailsDto>(json, DefaultJsonOptions);
    }

    /// <summary>
    /// Upload a CNAB file.
    /// </summary>
    public async Task<FileUploadResponseDto?> UploadFileAsync(
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StreamContent(fileStream), "file", fileName);

        var response = await httpClient.PostAsync("api/v1/file-upload/upload", content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            var problemResponse = JsonSerializer.Deserialize<ValidationProblemResponse>(json, DefaultJsonOptions);
            throw new ApiValidationException(problemResponse);
        }

        var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<FileUploadResponseDto>(responseJson, DefaultJsonOptions);
    }

    /// <summary>
    /// Get paginated list of file uploads.
    /// </summary>
    public async Task<PagedResponseDto<FileUploadDetailsDto>?> GetFileUploadsAsync(
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var url = $"api/v1/file-upload?page={page}&pageSize={pageSize}";
        var response = await httpClient.GetAsync(url, cancellationToken);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<PagedResponseDto<FileUploadDetailsDto>>(json, DefaultJsonOptions);
    }

    /// <summary>
    /// Get dashboard statistics.
    /// </summary>
    public async Task<DashboardStatsDto?> GetDashboardStatsAsync(CancellationToken cancellationToken = default)
    {
        var response = await httpClient.GetAsync("api/v1/dashboard/stats", cancellationToken);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return JsonSerializer.Deserialize<DashboardStatsDto>(json, DefaultJsonOptions);
    }
}

public class ApiValidationException : Exception
{
    public ValidationProblemResponse? ProblemResponse { get; }

    public ApiValidationException(ValidationProblemResponse? problemResponse)
        : base(problemResponse?.Detail ?? "Validation error")
    {
        ProblemResponse = problemResponse;
    }
}

public class ValidationProblemResponse
{
    [JsonPropertyName("status")]
    public int Status { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("detail")]
    public string Detail { get; set; } = string.Empty;

    [JsonPropertyName("extensions")]
    public Dictionary<string, object?>? Extensions { get; set; }
}
