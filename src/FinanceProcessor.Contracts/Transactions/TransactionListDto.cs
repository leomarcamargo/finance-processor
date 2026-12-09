namespace FinanceProcessor.Contracts.Transactions;

/// <summary>An imported transaction.</summary>
/// <param name="Id">The id of the transaction.</param>
/// <param name="FileUploadId">The upload the transaction came from.</param>
/// <param name="LineNumber">The line of that file, starting at 1.</param>
/// <param name="Type">The CNAB transaction type.</param>
/// <param name="Date">The date of the transaction.</param>
/// <param name="Time">The time of the transaction.</param>
/// <param name="Amount">Signed amount: negative for an expense.</param>
/// <param name="Cpf">Taxpayer ID of the beneficiary.</param>
/// <param name="CardNumber">The card used, as written in the file.</param>
/// <param name="StoreOwnerName">The name of the store owner.</param>
/// <param name="StoreName">The name of the store.</param>
public sealed record TransactionListDto(
    Guid Id,
    Guid FileUploadId,
    int LineNumber,
    TransactionType Type,
    DateOnly Date,
    TimeOnly Time,
    decimal Amount,
    string Cpf,
    string CardNumber,
    string StoreOwnerName,
    string StoreName);
