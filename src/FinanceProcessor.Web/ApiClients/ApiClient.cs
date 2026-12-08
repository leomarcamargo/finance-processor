using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FinanceProcessor.Application.DTOs;

namespace FinanceProcessor.Web.ApiClients;

/// <summary>Typed client of the Finance Processor API. The base address is resolved by Aspire service discovery.</summary>
public sealed class ApiClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<DashboardStatsDto>("api/v1/dashboard/stats", JsonOptions, cancellationToken)
        ?? new DashboardStatsDto();

    public async Task<PagedTransactionResponseDto> GetTransactionsAsync(
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<PagedTransactionResponseDto>(
            $"api/v1/transactions?page={page}&pageSize={pageSize}", JsonOptions, cancellationToken)
        ?? new PagedTransactionResponseDto();

    public async Task<PagedResponseDto<FileUploadDetailsDto>> GetFileUploadsAsync(
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default) =>
        await httpClient.GetFromJsonAsync<PagedResponseDto<FileUploadDetailsDto>>(
            $"api/v1/file-upload?page={page}&pageSize={pageSize}", JsonOptions, cancellationToken)
        ?? new PagedResponseDto<FileUploadDetailsDto>();

    /// <summary>Gets the details of an upload, or <see langword="null"/> when it does not exist.</summary>
    public async Task<FileUploadDetailsDto?> GetFileUploadDetailsAsync(
        Guid uploadId,
        CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync($"api/v1/file-upload/status/{uploadId}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<FileUploadDetailsDto>(JsonOptions, cancellationToken);
    }

    /// <summary>Uploads a CNAB file. Throws <see cref="ApiValidationException"/> when the API rejects it.</summary>
    public async Task<FileUploadResponseDto> UploadFileAsync(
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StreamContent(fileStream), "file", fileName);

        using var response = await httpClient.PostAsync("api/v1/file-upload/upload", content, cancellationToken);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var problem = await response.Content.ReadFromJsonAsync<UploadProblemDetails>(JsonOptions, cancellationToken);
            throw new ApiValidationException(problem);
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<FileUploadResponseDto>(JsonOptions, cancellationToken)
               ?? throw new InvalidOperationException("The API returned an empty upload response.");
    }
}

/// <summary>Problem Details returned by the upload endpoint when the file is rejected.</summary>
public sealed class UploadProblemDetails
{
    public int Status { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Detail { get; set; } = string.Empty;

    public int? InvalidRecords { get; set; }

    public List<ValidationErrorDetailDto> Errors { get; set; } = [];
}

public sealed class ApiValidationException(UploadProblemDetails? problem)
    : Exception(string.IsNullOrWhiteSpace(problem?.Detail) ? "The file was rejected by the API." : problem.Detail)
{
    public UploadProblemDetails? Problem { get; } = problem;
}
