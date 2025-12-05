using Confluent.Kafka;
using FinanceProcessor.Infrastructure.Core.Messaging;
using FinanceProcessor.Infrastructure.Core.Messaging.Messages;
using FinanceProcessor.Infrastructure.Core.Storage;
using FinanceProcessor.Application.Services;
using FinanceProcessor.Domain.Repositories;
using FinanceProcessor.Domain.Entities;
using FinanceProcessor.Domain.Enums;
using System.Text.Json;

namespace FinanceProcessor.Worker.DataImporter;

public class Worker(ILogger<Worker> logger,
    IConsumer<string, string> consumer,
    JsonSerializerOptions jsonOptions,
    IStorageProvider storageProvider,
    ICnabService cnabService,
    IFileUploadRepository fileUploadRepository,
    ITransactionRepository transactionRepository)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        consumer.Subscribe(TopicName.ImportData);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                logger.LogInformation("Waiting for messages on topic {TopicName}", TopicName.ImportData);

                var result = consumer.Consume(stoppingToken);
                var message = JsonSerializer.Deserialize<ImportDataMessage>(result.Message.Value, jsonOptions);
                if (message is null)
                {
                    logger.LogWarning("Invalid message received from topic {TopicName}", TopicName.ImportData);
                    continue;
                }

                await ProcessCnabFileAsync(message.FileUploadId, stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing CNAB import message.");
            }
        }
    }

    private async Task ProcessCnabFileAsync(Guid fileUploadId, CancellationToken cancellationToken)
    {
        // Get file upload record
        var fileUpload = await fileUploadRepository.GetByIdAsync(fileUploadId, cancellationToken);
        if (fileUpload is null)
        {
            logger.LogWarning("File upload record not found for ID {FileUploadId}", fileUploadId);
            return;
        }

        logger.LogInformation("Processing CNAB file: {FileName}", fileUpload.FileName);

        // Download file from blob storage
        var fileContent = await storageProvider.DownloadFileAsync(fileUpload.BlobPath, "cnab-files", cancellationToken);
        if (fileContent.Length == 0)
        {
            logger.LogWarning("File content is empty for {FileName}", fileUpload.FileName);
            return;
        }

        var fileContentString = System.Text.Encoding.UTF8.GetString(fileContent);

        // Parse valid CNAB lines into transaction data
        var transactionDataList = cnabService.ParseValidLines(fileContentString);
        logger.LogInformation("Parsed {RecordCount} valid transactions from {FileName}", transactionDataList.Count, fileUpload.FileName);

        if (transactionDataList.Count == 0)
        {
            logger.LogWarning("No valid transactions found in {FileName}", fileUpload.FileName);
            return;
        }

        // Convert parsed data to entities
        var transactions = transactionDataList.Select(td => new Transaction
        {
            FileUploadId = fileUploadId,
            Type = (TransactionType)td.Type,
            Date = td.Date,
            Amount = td.Amount * GetSignal(td.Type),
            Cpf = td.Cpf,
            CardNumber = td.CardNumber,
            Time = td.Time,
            StoreOwnerName = td.StoreOwnerName,
            StoreName = td.StoreName
        }).ToList();

        // Insert all transactions
        await transactionRepository.AddRangeAsync(transactions, cancellationToken);
        logger.LogInformation("Successfully imported {TransactionCount} transactions from {FileName}", transactions.Count, fileUpload.FileName);
    }

    private static decimal GetSignal(int type) => type switch
    {
        2 => -1m,
        3 => -1m,
        9 => -1m,
        _ => 1m
    };
}