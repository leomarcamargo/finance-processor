using FinanceProcessor.Domain.Entities;
using FinanceProcessor.Domain.Repositories;
using FinanceProcessor.Infrastructure.Data.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FinanceProcessor.Infrastructure.Data.Repositories;

public class TransactionRepository(FinanceProcessorContext context)
    : Repository<Transaction>(context), ITransactionRepository
{
    public void AddRange(IEnumerable<Transaction> transactions) => Context.Transactions.AddRange(transactions);

    public async Task<(IReadOnlyList<Transaction> Items, int TotalCount)> GetPagedAsync(Guid? fileUploadId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = Filter(fileUploadId);
        var totalCount = await query.CountAsync(cancellationToken);

        // Many lines share the same date and time, so the id makes the order, and the pages, deterministic.
        var items = await query
            .AsNoTracking()
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.Time)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<decimal> GetTotalAmountAsync(Guid? fileUploadId,
        CancellationToken cancellationToken) =>
        await Filter(fileUploadId).SumAsync(x => x.Amount, cancellationToken);

    private IQueryable<Transaction> Filter(Guid? fileUploadId) =>
        fileUploadId is { } id ? Context.Transactions.Where(x => x.FileUploadId == id) : Context.Transactions;

    public Task<int> GetCountAsync(CancellationToken cancellationToken) =>
        Context.Transactions.CountAsync(cancellationToken);
}
