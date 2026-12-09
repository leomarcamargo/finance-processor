using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Domain.Enums;

namespace FinanceProcessor.Domain.Entities;

/// <summary>One line of an imported CNAB file. <see cref="FileUploadId"/> and <see cref="LineNumber"/> identify it.</summary>
public class Transaction : Entity
{
    public Guid FileUploadId { get; set; }

    /// <summary>The line of the file it came from, starting at 1. Unique within a file.</summary>
    public int LineNumber { get; set; }

    public TransactionType Type { get; set; }

    public DateOnly Date { get; set; }

    /// <summary>The amount with the sign of its type: negative for an expense.</summary>
    public decimal Amount { get; set; }

    public string Cpf { get; set; } = string.Empty;

    public string CardNumber { get; set; } = string.Empty;

    public TimeOnly Time { get; set; }

    public string StoreOwnerName { get; set; } = string.Empty;

    public string StoreName { get; set; } = string.Empty;

    public FileUpload? FileUpload { get; set; }
}
