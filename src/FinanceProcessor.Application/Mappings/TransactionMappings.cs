using FinanceProcessor.Contracts.Transactions;
using FinanceProcessor.Domain.Entities;
using DomainType = FinanceProcessor.Domain.Enums.TransactionType;

namespace FinanceProcessor.Application.Mappings;

public static class TransactionMappings
{
    extension(Transaction transaction)
    {
        public TransactionListDto ToListDto() => new(
            transaction.Id,
            transaction.FileUploadId,
            transaction.LineNumber,
            transaction.Type.ToContract(),
            transaction.Date,
            transaction.Time,
            transaction.Amount,
            transaction.Cpf,
            transaction.CardNumber,
            transaction.StoreOwnerName,
            transaction.StoreName);
    }

    extension(DomainType type)
    {
        public TransactionType ToContract() => type switch
        {
            DomainType.Debit => TransactionType.Debit,
            DomainType.BankSlip => TransactionType.BankSlip,
            DomainType.Financing => TransactionType.Financing,
            DomainType.Credit => TransactionType.Credit,
            DomainType.LoanReceipt => TransactionType.LoanReceipt,
            DomainType.Sales => TransactionType.Sales,
            DomainType.TedReceipt => TransactionType.TedReceipt,
            DomainType.DocReceipt => TransactionType.DocReceipt,
            DomainType.Rent => TransactionType.Rent,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown transaction type.")
        };
    }
}
