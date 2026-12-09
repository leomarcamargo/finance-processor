using FinanceProcessor.Domain.Abstractions;
using FinanceProcessor.Domain.Exceptions;
using FinanceProcessor.Infrastructure.Data.Contexts;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FinanceProcessor.Infrastructure.Data.Repositories;

public sealed class UnitOfWork(FinanceProcessorContext context) : IUnitOfWork
{
    // SQL Server errors raised by a unique index or a unique constraint.
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyConflictException("The row was changed by another process.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            throw new DuplicateKeyException("A row with the same unique key already exists.", ex);
        }
    }
}
