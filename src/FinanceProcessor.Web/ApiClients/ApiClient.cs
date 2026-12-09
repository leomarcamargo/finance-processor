using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FinanceProcessor.Contracts.Common;
using FinanceProcessor.Contracts.Dashboard;
using FinanceProcessor.Contracts.FileUploads;
using FinanceProcessor.Contracts.Transactions;

namespace FinanceProcessor.Web.ApiClients;

/// <summary>Typed client of the Finance Processor API. The base address is resolved by Aspire service discovery.</summary>
public sealed class ApiClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken) =>
        await httpClient.GetFromJsonAsync<DashboardStatsDto>("api/v1/dashboard/stats", JsonOptions, cancellationToken)
        ?? throw EmptyResponse();

    public async Task<PagedTransactionResponseDto> GetTransactionsAsync(Guid? fileId,
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        await httpClient.GetFromJsonAsync<PagedTransactionResponseDto>(
            $"api/v1/transactions?page={page}&pageSize={pageSize}{(fileId is { } id ? $"&fileId={id}" : null)}", JsonOptions, cancellationToken)
        ?? throw EmptyResponse();

    public async Task<PagedResponseDto<FileUploadDetailsDto>> GetFilesAsync(int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        await httpClient.GetFromJsonAsync<PagedResponseDto<FileUploadDetailsDto>>(
            $"api/v1/files?page={page}&pageSize={pageSize}", JsonOptions, cancellationToken)
        ?? throw EmptyResponse();

    /// <summary>Gets the details of an upload.</summary>
    /// <param name="fileId">The id of the upload.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The upload, or <see langword="null"/> when it does not exist.</returns>
    public async Task<FileUploadDetailsDto?> GetFileAsync(Guid fileId,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync($"api/v1/files/{fileId}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<FileUploadDetailsDto>(JsonOptions, cancellationToken);
    }

    /// <summary>Uploads a CNAB file. The API accepts it at once and imports it in the background.</summary>
    /// <param name="fileStream">The content of the file. It is sent once: an upload is never retried.</param>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="cancellationToken">Cancels the upload.</param>
    /// <returns>The accepted upload, with the status <c>Pending</c>.</returns>
    /// <exception cref="ApiValidationException">The file is not a valid CNAB file.</exception>
    /// <exception cref="DuplicateFileException">The same file was already uploaded.</exception>
    public async Task<FileUploadResponseDto> UploadFileAsync(Stream fileStream,
        string fileName,
        CancellationToken cancellationToken)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StreamContent(fileStream), "file", fileName);

        using var response = await httpClient.PostAsync("api/v1/files", content, cancellationToken);

        if (response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict)
        {
            var problem = await response.Content.ReadFromJsonAsync<UploadProblemDetails>(JsonOptions, cancellationToken);

            if (response.StatusCode == HttpStatusCode.Conflict && problem?.ExistingFileUploadId is { } existingId)
                throw new DuplicateFileException(existingId, problem.Detail ?? "The file was already uploaded.");

            throw new ApiValidationException(problem);
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<FileUploadResponseDto>(JsonOptions, cancellationToken)
               ?? throw EmptyResponse();
    }

    private static InvalidOperationException EmptyResponse() => new("The API returned an empty response.");
}

/// <summary>Problem Details returned by the upload endpoint when the file is rejected.</summary>
/// <param name="Status">The HTTP status code.</param>
/// <param name="Title">A short description of the problem.</param>
/// <param name="Detail">The explanation for the user.</param>
/// <param name="InvalidRecords">How many lines are invalid, when the content was rejected.</param>
/// <param name="TotalErrors">How many errors the file has; <paramref name="Errors"/> has only the first ones.</param>
/// <param name="Errors">The first errors of the file.</param>
/// <param name="ExistingFileUploadId">The first upload of the same content, when the file is a duplicate.</param>
public sealed record UploadProblemDetails(
    int Status,
    string? Title,
    string? Detail,
    int? InvalidRecords,
    int? TotalErrors,
    IReadOnlyList<ValidationErrorDto>? Errors,
    Guid? ExistingFileUploadId);

public sealed class ApiValidationException(UploadProblemDetails? problem)
    : Exception(string.IsNullOrWhiteSpace(problem?.Detail) ? "The file was rejected by the API." : problem.Detail)
{
    public UploadProblemDetails? Problem { get; } = problem;
}

/// <summary>The same content was already uploaded; <see cref="ExistingFileUploadId"/> is the first upload.</summary>
public sealed class DuplicateFileException(Guid existingFileUploadId,
    string detail) : Exception(detail)
{
    public Guid ExistingFileUploadId { get; } = existingFileUploadId;
}
