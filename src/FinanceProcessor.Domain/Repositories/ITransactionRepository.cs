using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Domain.Entities;

namespace FinanceProcessor.Domain.Repositories;

public interface ITransactionRepository : IRepository<Transaction>
{
    Task AddRangeAsync(IEnumerable<Transaction> transactions, 
        CancellationToken cancellationToken = default);

    Task<(List<Transaction> Items, int TotalCount)> GetPagedAsync(int page, 
        int pageSize, 
        CancellationToken cancellationToken = default);

    Task<decimal> GetTotalAmountAsync(CancellationToken cancellationToken = default);

    Task<int> GetCountAsync(CancellationToken cancellationToken = default);
}
