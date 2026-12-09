namespace FinanceProcessor.Contracts.Transactions;

/// <summary>The CNAB transaction types, serialized by name.</summary>
public enum TransactionType
{
    Debit = 1,
    BankSlip = 2,
    Financing = 3,
    Credit = 4,
    LoanReceipt = 5,
    Sales = 6,
    TedReceipt = 7,
    DocReceipt = 8,
    Rent = 9
}
