namespace FinanceProcessor.Domain.Abstractions;

/// <summary>Writes every change made through the repositories of the same scope in one database transaction.</summary>
public interface IUnitOfWork
{
    /// <summary>Saves the pending changes.</summary>
    /// <param name="cancellationToken">Cancels the save; nothing is written.</param>
    /// <exception cref="Exceptions.DuplicateKeyException">A unique index rejected a row.</exception>
    /// <exception cref="Exceptions.ConcurrencyConflictException">Another process changed a row first.</exception>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
