using FinanceProcessor.Domain.Entities;
using FinanceProcessor.Domain.Repositories;
using FinanceProcessor.Infrastructure.Data.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FinanceProcessor.Infrastructure.Data.Repositories;

public class TransactionRepository(FinanceProcessorContext context)
    : Repository<Transaction>(context), ITransactionRepository
{
    public async Task AddRangeAsync(IEnumerable<Transaction> transactions,
        CancellationToken cancellationToken = default)
    {
        await Context.Transactions.AddRangeAsync(transactions, cancellationToken);
        await Context.SaveChangesAsync(cancellationToken);
    }

    public async Task<(List<Transaction> Items, int TotalCount)> GetPagedAsync(int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var totalCount = await Context.Transactions.CountAsync(cancellationToken);
        var items = await Context.Transactions
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.Time)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        
        return (items, totalCount);
    }

    public async Task<decimal> GetTotalAmountAsync(CancellationToken cancellationToken = default)
    {
        return await Context.Transactions
            .SumAsync(x => x.Amount, cancellationToken);
    }

    public async Task<int> GetCountAsync(CancellationToken cancellationToken = default)
    {
        return await Context.Transactions.CountAsync(cancellationToken);
    }

    public new async Task<List<Transaction>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await Context.Transactions.ToListAsync(cancellationToken);
    }
}
