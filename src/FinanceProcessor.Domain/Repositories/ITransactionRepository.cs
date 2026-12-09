using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Domain.Entities;

namespace FinanceProcessor.Domain.Repositories;

/// <summary>Imported transactions.</summary>
public interface ITransactionRepository : IRepository<Transaction>
{
    /// <summary>Adds the transactions of a file to the unit of work.</summary>
    /// <param name="transactions">The transactions to add.</param>
    void AddRange(IEnumerable<Transaction> transactions);

    /// <summary>Gets a page of transactions, the most recent first.</summary>
    /// <param name="fileUploadId">Only the transactions of this upload, or every transaction when null.</param>
    /// <param name="page">The page number, starting at 1.</param>
    /// <param name="pageSize">The number of items of a page.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The transactions of the page, not tracked, and the number of matching transactions.</returns>
    Task<(IReadOnlyList<Transaction> Items, int TotalCount)> GetPagedAsync(Guid? fileUploadId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    /// <summary>Sums the signed amounts.</summary>
    /// <param name="fileUploadId">Only the transactions of this upload, or every transaction when null.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The sum.</returns>
    Task<decimal> GetTotalAmountAsync(Guid? fileUploadId,
        CancellationToken cancellationToken);

    /// <summary>Counts every transaction.</summary>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The number of transactions.</returns>
    Task<int> GetCountAsync(CancellationToken cancellationToken);
}
