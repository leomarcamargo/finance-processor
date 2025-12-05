using FinanceProcessor.Application.DTOs;
using FinanceProcessor.Application.Services;
using FinanceProcessor.Domain.Entities;
using FinanceProcessor.Domain.Repositories;
using FinanceProcessor.Infrastructure.Core.Messaging;
using FinanceProcessor.Infrastructure.Core.Messaging.Messages;
using FinanceProcessor.Infrastructure.Core.Storage;
using Microsoft.AspNetCore.Mvc;
using Asp.Versioning;
using FinanceProcessor.API.Models;

namespace FinanceProcessor.API.Endpoints;

public static class FileUploadEndpoints
{
    public static WebApplication MapFileUploadEndpoints(this WebApplication app)
    {
        var versionSet = app.NewApiVersionSet()
            .HasApiVersion(new ApiVersion(1, 0))
            .ReportApiVersions()
            .Build();

        var group = app.MapGroup("/api/v{version:apiVersion}/file-upload")
            .WithApiVersionSet(versionSet)
            .WithName("FileUpload")
            .WithTags("File Upload");

        group.MapPost("/upload", UploadFileAsync)
            .WithName("UploadCnabFile")
            .WithDescription("Upload a CNAB file for processing. Validates format, size and content before storing.")
            .WithSummary("Upload CNAB file")
            .Accepts<UploadFileFormRequest>("multipart/form-data")
            .Produces<FileUploadResponseDto>(StatusCodes.Status200OK, contentType: "application/json")
            .Produces(StatusCodes.Status400BadRequest)
            .DisableAntiforgery();

        group.MapGet("/status/{id:guid}", GetFileUploadStatusAsync)
            .WithName("GetFileUploadStatus")
            .WithDescription("Get detailed information about a specific file upload including filename, size, hash and upload date.")
            .WithSummary("Get upload status")
            .Produces<FileUploadDetailsDto>(StatusCodes.Status200OK, contentType: "application/json")
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/", GetFileUploadsAsync)
            .WithName("GetFileUploads")
            .WithDescription("Get a paginated list of all file uploads. Returns 10 items per page by default.")
            .WithSummary("Get file uploads")
            .Produces<PagedResponseDto<FileUploadDetailsDto>>(StatusCodes.Status200OK, contentType: "application/json");

        return app;
    }

    private static async Task<IResult> UploadFileAsync(
        [FromForm] UploadFileFormRequest formRequest,
        ICnabService cnabService,
        IStorageProvider storageProvider,
        IFileUploadRepository fileUploadRepository,
        IMessagingProvider messagingProvider,
        CancellationToken cancellationToken)
    {
        var file = formRequest.File;

        if (file.Length == 0)
        {
            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Error",
                Detail = "File content cannot be empty."
            };
            return Results.BadRequest(problemDetails);
        }

        if (string.IsNullOrWhiteSpace(file.FileName))
        {
            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Error",
                Detail = "File name cannot be empty."
            };
            return Results.BadRequest(problemDetails);
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension != ".txt")
        {
            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Error",
                Detail = "Only .txt files are allowed."
            };
            return Results.BadRequest(problemDetails);
        }

        const long maxFileSize = 10 * 1024 * 1024;
        if (file.Length > maxFileSize)
        {
            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation Error",
                Detail = $"File size exceeds maximum limit of {maxFileSize / (1024 * 1024)}MB."
            };
            return Results.BadRequest(problemDetails);
        }

        byte[] fileContent;
        using (var memoryStream = new MemoryStream())
        {
            await file.CopyToAsync(memoryStream, cancellationToken);
            fileContent = memoryStream.ToArray();
        }

        var fileContentString = System.Text.Encoding.UTF8.GetString(fileContent);
        var validationResult = cnabService.ValidateFile(fileContentString);

        if (!validationResult.IsValid)
        {
            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "File Validation Error",
                Detail = validationResult.Message,
                Extensions = new Dictionary<string, object?>
                {
                    { "invalidRecords", validationResult.InvalidLines },
                    { "errors", validationResult.Errors }
                }
            };
            return Results.BadRequest(problemDetails);
        }

        var blobPath = await storageProvider.UploadFileAsync(
            fileContent,
            file.FileName,
            "cnab-files",
            cancellationToken);

        var fileUpload = new FileUpload
        {
            Id = Guid.NewGuid(),
            FileName = Path.GetFileName(file.FileName),
            BlobPath = blobPath,
            FileSizeBytes = fileContent.Length,
            FileHash = storageProvider.CalculateFileHash(fileContent),
            UploadedAt = DateTime.UtcNow
        };

        await fileUploadRepository.AddAsync(fileUpload, cancellationToken);

        var importDataMessage = new ImportDataMessage(fileUpload.Id);

        await messagingProvider.ProduceAsync(TopicName.ImportData, importDataMessage, cancellationToken);

        var response = new FileUploadResponseDto
        {
            FileUploadId = fileUpload.Id,
            FileName = fileUpload.FileName,
            FileSizeBytes = fileUpload.FileSizeBytes,
            UploadedAt = fileUpload.UploadedAt
        };

        return Results.Ok(response);
    }

    private static async Task<IResult> GetFileUploadStatusAsync(
        Guid id,
        IFileUploadRepository fileUploadRepository,
        CancellationToken cancellationToken)
    {
        var fileUpload = await fileUploadRepository.GetByIdAsync(id, cancellationToken);

        if (fileUpload == null)
        {
            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Not Found",
                Detail = "File upload not found."
            };
            return Results.NotFound(problemDetails);
        }

        var response = new FileUploadDetailsDto
        {
            FileUploadId = fileUpload.Id,
            FileName = fileUpload.FileName,
            FileSizeBytes = fileUpload.FileSizeBytes,
            FileHash = fileUpload.FileHash ?? string.Empty,
            UploadedAt = fileUpload.UploadedAt
        };

        return Results.Ok(response);
    }

    private static async Task<IResult> GetFileUploadsAsync(
        IFileUploadRepository fileUploadRepository,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 100) pageSize = 100;

        var (uploads, totalCount) = await fileUploadRepository.GetPagedAsync(page, pageSize, cancellationToken);

        var items = uploads.Select(fu => new FileUploadDetailsDto
        {
            FileUploadId = fu.Id,
            FileName = fu.FileName,
            FileSizeBytes = fu.FileSizeBytes,
            FileHash = fu.FileHash ?? string.Empty,
            UploadedAt = fu.UploadedAt
        }).ToList();

        var response = new PagedResponseDto<FileUploadDetailsDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = totalCount
        };

        return Results.Ok(response);
    }
}