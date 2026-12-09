using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Infrastructure.Data.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FinanceProcessor.Infrastructure.Data.Repositories;

public abstract class Repository<T>(FinanceProcessorContext context) : IRepository<T> where T : Entity
{
    protected FinanceProcessorContext Context { get; } = context;

    public Task<T?> GetByIdAsync(Guid id,
        CancellationToken cancellationToken) =>
        Context.Set<T>().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public void Add(T entity) => Context.Set<T>().Add(entity);
}
