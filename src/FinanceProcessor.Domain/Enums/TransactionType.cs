namespace FinanceProcessor.Domain.Enums;

/// <summary>The transaction types of the CNAB layout, by their code in the file.</summary>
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

public static class TransactionTypeExtensions
{
    extension(TransactionType type)
    {
        /// <summary>Bank slip, financing, and rent take money out of the store; every other type brings money in.</summary>
        public bool IsIncome => type is not (TransactionType.BankSlip or TransactionType.Financing or TransactionType.Rent);


        /// <summary>The amount with the sign of the type: positive for income, negative for an expense.</summary>
        public decimal ApplySign(decimal amount)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(amount);
            return type.IsIncome ? amount : -amount;
        }
    }
}
