using FinanceProcessor.Application.Paging;
using Asp.Versioning;
using FinanceProcessor.API.Models;
using FinanceProcessor.API.Observability;
using FinanceProcessor.API.Outbox;
using FinanceProcessor.Application.Cnab;
using FinanceProcessor.Application.Files;
using FinanceProcessor.Application.Mappings;
using FinanceProcessor.Contracts.Common;
using FinanceProcessor.Contracts.FileUploads;
using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Domain.Entities;
using FinanceProcessor.Domain.Exceptions;
using FinanceProcessor.Domain.Repositories;
using FinanceProcessor.Infrastructure.Core.Correlation;
using FinanceProcessor.Infrastructure.Core.Storage;
using Microsoft.AspNetCore.Mvc;

namespace FinanceProcessor.API.Endpoints;

public static partial class FileEndpoints
{
    private const long MaxFileSize = 10 * 1024 * 1024;

    // A large invalid file can have thousands of errors; the response stays small and the total is reported.
    private const int MaxErrorsReturned = 100;

    public static WebApplication MapFileEndpoints(this WebApplication app)
    {
        var versionSet = app.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1, 0))
            .ReportApiVersions()
            .Build();

        var group = app.MapGroup("/api/v{version:apiVersion}/files")
            .WithApiVersionSet(versionSet)
            .WithName("Files")
            .WithTags("Files");

        group.MapPost("/", UploadFileAsync)
            .WithName("UploadFile")
            .WithDescription("Uploads a CNAB file. The file is validated, stored, and queued for import; the response returns at once with the status Pending. The same content can be uploaded only once. A rejected file returns its first 100 errors and their total.")
            .WithSummary("Upload a CNAB file")
            .Accepts<UploadFileFormRequest>("multipart/form-data")
            .Produces<FileUploadResponseDto>(StatusCodes.Status202Accepted, contentType: "application/json")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .DisableAntiforgery();

        group.MapGet("/{id:guid}", GetFileAsync)
            .WithName("GetFile")
            .WithDescription("Gets an upload and the status of its import: Pending, Processing, Imported, or Failed.")
            .WithSummary("Get a file")
            .Produces<FileUploadDetailsDto>(StatusCodes.Status200OK, contentType: "application/json")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/", GetFilesAsync)
            .WithName("GetFiles")
            .WithDescription("Gets a page of the uploads, the most recent first.")
            .WithSummary("List files")
            .Produces<PagedResponseDto<FileUploadDetailsDto>>(StatusCodes.Status200OK, contentType: "application/json")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }

    private static async Task<IResult> UploadFileAsync([FromForm] UploadFileFormRequest formRequest,
        ICnabService cnabService,
        IStorageProvider storageProvider,
        IFileUploadRepository fileUploadRepository,
        IUnitOfWork unitOfWork,
        ImportRequestPublisher importRequestPublisher,
        ICorrelationContext correlationContext,
        TimeProvider timeProvider,
        UploadMetrics metrics,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var file = formRequest.File;
        var fileName = Path.GetFileName(file.FileName);

        var requestError = ValidateRequest(file, fileName);
        if (requestError is not null)
        {
            metrics.Invalid();
            return ValidationError(requestError);
        }

        var content = await ReadAsync(file, cancellationToken);

        var validationResult = cnabService.ValidateFile(CnabDecoder.Decode(content));
        if (!validationResult.IsValid)
        {
            metrics.Invalid();
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "File Validation Error",
                detail: validationResult.Message,
                extensions: new Dictionary<string, object?>
                {
                    ["invalidRecords"] = validationResult.InvalidLines,
                    ["totalErrors"] = validationResult.Errors.Count,
                    ["errors"] = validationResult.Errors.Take(MaxErrorsReturned).Select(error => error.ToContract()).ToList()
                });
        }

        var fileHash = FileHash.Compute(content);

        var existing = await fileUploadRepository.GetByHashAsync(fileHash, cancellationToken);
        if (existing is not null)
        {
            metrics.Duplicate();
            return DuplicateFile(existing);
        }

        // The blob name comes from the id, never from the name sent by the client.
        var id = Guid.CreateVersion7();
        var blobName = $"uploads/{id:N}.txt";
        await storageProvider.UploadFileAsync(content, blobName, StorageContainers.CnabFiles, cancellationToken);

        var upload = FileUpload.Create(id,
            fileName,
            blobName,
            content.Length,
            fileHash,
            correlationContext.CorrelationId,
            timeProvider.GetUtcNow());

        fileUploadRepository.Add(upload);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateKeyException)
        {
            // The same content was uploaded at the same time by another request, which won.
            await storageProvider.DeleteFileAsync(blobName, StorageContainers.CnabFiles, CancellationToken.None);

            metrics.Duplicate();
            var winner = await fileUploadRepository.GetByHashAsync(fileHash, cancellationToken);
            return winner is not null ? DuplicateFile(winner) : Results.Conflict();
        }

        // When Kafka is down the request still succeeds: the upload is stored, and the outbox publishes it later.
        if (!await importRequestPublisher.TryPublishAsync(upload, cancellationToken))
        {
            metrics.PublishFailed();
            LogQueuedForRetry(loggerFactory.CreateLogger(nameof(FileEndpoints)), upload.Id);
        }

        metrics.Accepted();

        return Results.Accepted($"/api/v1/files/{upload.Id}", upload.ToResponseDto());
    }

    private static async Task<IResult> GetFileAsync(Guid id,
        IFileUploadRepository fileUploadRepository,
        CancellationToken cancellationToken)
    {
        var upload = await fileUploadRepository.GetByIdAsync(id, cancellationToken);

        return upload is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Not Found", detail: "File not found.")
            : Results.Ok(upload.ToDetailsDto());
    }

    private static async Task<IResult> GetFilesAsync(IFileUploadRepository fileUploadRepository,
        int page = 1,
        int pageSize = PageRequest.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var pagingErrors = PageRequest.Validate(page, pageSize);
        if (pagingErrors.Count > 0)
            return Results.ValidationProblem(pagingErrors);

        var (uploads, totalCount) = await fileUploadRepository.GetPagedAsync(page, pageSize, cancellationToken);

        return Results.Ok(new PagedResponseDto<FileUploadDetailsDto>(uploads.Select(upload => upload.ToDetailsDto()).ToList(),
            page,
            pageSize,
            totalCount));
    }

    private static string? ValidateRequest(IFormFile file,
        string fileName)
    {
        if (file.Length == 0)
            return "File content cannot be empty.";

        if (string.IsNullOrWhiteSpace(fileName))
            return "File name cannot be empty.";

        if (fileName.Length > FileUpload.MaxFileNameLength)
            return $"File name must not be longer than {FileUpload.MaxFileNameLength} characters.";

        if (!string.Equals(Path.GetExtension(fileName), ".txt", StringComparison.OrdinalIgnoreCase))
            return "Only .txt files are allowed.";

        if (file.Length > MaxFileSize)
            return $"File size exceeds maximum limit of {MaxFileSize / (1024 * 1024)}MB.";

        return null;
    }

    private static async Task<byte[]> ReadAsync(IFormFile file,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        using var buffer = new MemoryStream((int)file.Length);
        await stream.CopyToAsync(buffer, cancellationToken);
        return buffer.ToArray();
    }

    private static IResult ValidationError(string detail) =>
        Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Validation Error", detail: detail);

    private static IResult DuplicateFile(FileUpload existing) =>
        Results.Problem(statusCode: StatusCodes.Status409Conflict,
            title: "Duplicate File",
            detail: $"This file was already uploaded on {existing.UploadedAt:yyyy-MM-dd HH:mm:ss} UTC as '{existing.FileName}'.",
            extensions: new Dictionary<string, object?>
            {
                ["existingFileUploadId"] = existing.Id,
                ["existingStatus"] = existing.Status.ToString()
            });

    [LoggerMessage(Level = LogLevel.Warning, Message = "File upload {FileUploadId} was stored, but its import request will be published by the outbox.")]
    private static partial void LogQueuedForRetry(ILogger logger,
        Guid fileUploadId);
}
