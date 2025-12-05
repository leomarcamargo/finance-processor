namespace FinanceProcessor.Domain.Entities;

using FinanceProcessor.Domain.Enums;

public class Transaction : Abstractions.Entity
{
    public Guid FileUploadId { get; set; }
    public TransactionType Type { get; set; }
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public string Cpf { get; set; } = string.Empty;
    public string CardNumber { get; set; } = string.Empty;
    public TimeOnly Time { get; set; }
    public string StoreOwnerName { get; set; } = string.Empty;
    public string StoreName { get; set; } = string.Empty;
    public FileUpload? FileUpload { get; set; }
}
