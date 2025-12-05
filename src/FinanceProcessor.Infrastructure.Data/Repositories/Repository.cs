using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Infrastructure.Data.Contexts;
using Microsoft.EntityFrameworkCore;

namespace FinanceProcessor.Infrastructure.Data.Repositories;

public class Repository<T>(FinanceProcessorContext context) : IRepository<T> where T : Entity
{
    protected readonly FinanceProcessorContext Context = context;

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await Context.Set<T>().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<List<T>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await Context.Set<T>().ToListAsync(cancellationToken);
    }

    public async Task<T> AddAsync(T entity, CancellationToken cancellationToken)
    {
        await Context.Set<T>().AddAsync(entity, cancellationToken);
        await Context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task UpdateAsync(T entity, CancellationToken cancellationToken)
    {
        Context.Set<T>().Update(entity);
        await Context.SaveChangesAsync(cancellationToken);
    }

    public IQueryable<T> Query()
    {
        return Context.Set<T>();
    }
}