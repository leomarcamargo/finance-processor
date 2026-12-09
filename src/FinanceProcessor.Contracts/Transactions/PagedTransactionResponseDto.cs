using FinanceProcessor.Contracts.Common;

namespace FinanceProcessor.Contracts.Transactions;

/// <summary>A page of transactions and the total of all of them.</summary>
/// <param name="Items">The transactions of the page.</param>
/// <param name="Page">The page number, starting at 1.</param>
/// <param name="PageSize">The number of items of a page.</param>
/// <param name="TotalItems">The number of transactions.</param>
/// <param name="TotalAmount">Sum of every transaction, not only of this page.</param>
public sealed record PagedTransactionResponseDto(
    IReadOnlyList<TransactionListDto> Items,
    int Page,
    int PageSize,
    int TotalItems,
    decimal TotalAmount) : PagedResponseDto<TransactionListDto>(Items, Page, PageSize, TotalItems);
