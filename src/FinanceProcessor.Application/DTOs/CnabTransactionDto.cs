using FinanceProcessor.Domain.Enums;

namespace FinanceProcessor.Application.DTOs;

/// <summary>One line of a CNAB file as written in it.</summary>
/// <param name="LineNumber">The line of the file, starting at 1.</param>
/// <param name="Type">The transaction type.</param>
/// <param name="Date">The date of the transaction.</param>
/// <param name="Amount">The amount without sign: the type gives it.</param>
/// <param name="Cpf">Taxpayer ID of the beneficiary.</param>
/// <param name="CardNumber">The card used.</param>
/// <param name="Time">The time of the transaction.</param>
/// <param name="StoreOwnerName">The name of the store owner.</param>
/// <param name="StoreName">The name of the store.</param>
public sealed record CnabTransactionDto(
    int LineNumber,
    TransactionType Type,
    DateOnly Date,
    decimal Amount,
    string Cpf,
    string CardNumber,
    TimeOnly Time,
    string StoreOwnerName,
    string StoreName);
