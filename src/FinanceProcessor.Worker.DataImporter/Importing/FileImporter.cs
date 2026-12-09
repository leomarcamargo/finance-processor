using FinanceProcessor.Application.Cnab;
using FinanceProcessor.Application.Files;
using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Domain.Entities;
using FinanceProcessor.Domain.Enums;
using FinanceProcessor.Domain.Repositories;
using FinanceProcessor.Infrastructure.Core.Storage;

namespace FinanceProcessor.Worker.DataImporter.Importing;

/// <summary>
/// Imports one uploaded file. It is idempotent: a file already imported (or failed) is skipped, and the unique index on
/// (file, line) rejects a second copy of any line. The transactions and the <see cref="FileUploadStatus.Imported"/>
/// status are saved in the same database transaction, so a file is never half imported.
/// </summary>
public sealed partial class FileImporter(IFileUploadRepository fileUploadRepository,
    ITransactionRepository transactionRepository,
    IUnitOfWork unitOfWork,
    IStorageProvider storageProvider,
    ICnabService cnabService,
    TimeProvider timeProvider,
    ILogger<FileImporter> logger)
{
    /// <exception cref="CnabFormatException">The file is not valid CNAB. Permanent.</exception>
    /// <exception cref="FileIntegrityException">The stored file changed after the upload. Permanent.</exception>
    public async Task<ImportResult> ImportAsync(Guid fileUploadId,
        CancellationToken cancellationToken)
    {
        var upload = await fileUploadRepository.GetByIdAsync(fileUploadId, cancellationToken);
        if (upload is null)
        {
            LogNotFound(fileUploadId);
            return new ImportResult(ImportOutcome.NotFound);
        }

        if (upload.IsFinal)
        {
            LogAlreadyFinal(fileUploadId, upload.Status);
            return new ImportResult(ImportOutcome.AlreadyFinal);
        }

        // The message arrived, so it was published, even if the API could not record it.
        upload.MarkPublished(Now);
        upload.StartProcessing();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var content = await storageProvider.DownloadFileAsync(upload.BlobPath, StorageContainers.CnabFiles, cancellationToken);

        if (!string.Equals(FileHash.Compute(content), upload.FileHash, StringComparison.Ordinal))
            throw new FileIntegrityException($"The stored file does not match the SHA-256 recorded at upload ({upload.FileHash}).");

        var lines = cnabService.Parse(CnabDecoder.Decode(content));

        var transactions = lines.Select(line => new Transaction
        {
            Id = Guid.CreateVersion7(),
            FileUploadId = upload.Id,
            LineNumber = line.LineNumber,
            Type = line.Type,
            Date = line.Date,
            Amount = line.Type.ApplySign(line.Amount),
            Cpf = line.Cpf,
            CardNumber = line.CardNumber,
            Time = line.Time,
            StoreOwnerName = line.StoreOwnerName,
            StoreName = line.StoreName
        }).ToList();

        transactionRepository.AddRange(transactions);
        upload.CompleteImport(transactions.Count, transactions.Sum(t => t.Amount), Now);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        LogImported(upload.Id, upload.FileName, transactions.Count);
        return new ImportResult(ImportOutcome.Imported, transactions.Count);
    }

    /// <summary>Marks the file as failed, unless it already reached a final status.</summary>
    public async Task MarkFailedAsync(Guid fileUploadId,
        string reason,
        CancellationToken cancellationToken)
    {
        var upload = await fileUploadRepository.GetByIdAsync(fileUploadId, cancellationToken);
        if (upload is null || upload.IsFinal)
            return;

        upload.Fail(reason, Now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private DateTimeOffset Now => timeProvider.GetUtcNow();

    [LoggerMessage(Level = LogLevel.Warning, Message = "File upload {FileUploadId} does not exist. The import request is ignored.")]
    private partial void LogNotFound(Guid fileUploadId);

    [LoggerMessage(Level = LogLevel.Information, Message = "File upload {FileUploadId} is already {Status}. The duplicated import request is ignored.")]
    private partial void LogAlreadyFinal(Guid fileUploadId,
        FileUploadStatus status);

    [LoggerMessage(Level = LogLevel.Information, Message = "Imported {TransactionCount} transactions of file upload {FileUploadId} ({FileName}).")]
    private partial void LogImported(Guid fileUploadId,
        string fileName,
        int transactionCount);
}
