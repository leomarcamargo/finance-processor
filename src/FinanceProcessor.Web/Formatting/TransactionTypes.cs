using FinanceProcessor.Contracts.Transactions;

namespace FinanceProcessor.Web.Formatting;

/// <summary>Display names of the CNAB transaction types.</summary>
public static class TransactionTypes
{
    public static string Name(TransactionType type) => type switch
    {
        TransactionType.Debit => "Debit",
        TransactionType.BankSlip => "Bank slip",
        TransactionType.Financing => "Financing",
        TransactionType.Credit => "Credit",
        TransactionType.LoanReceipt => "Loan receipt",
        TransactionType.Sales => "Sales",
        TransactionType.TedReceipt => "TED receipt",
        TransactionType.DocReceipt => "DOC receipt",
        TransactionType.Rent => "Rent",
        _ => type.ToString()
    };
}
