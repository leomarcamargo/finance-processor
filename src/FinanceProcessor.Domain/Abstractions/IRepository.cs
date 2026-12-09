namespace FinanceProcessor.Domain.Abstractions;

/// <summary>The operations every repository has.</summary>
/// <typeparam name="T">The entity type.</typeparam>
public interface IRepository<T> where T : Entity
{
    /// <summary>Gets an entity, tracked, so its changes are saved by the unit of work.</summary>
    /// <param name="id">The id of the entity.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The entity, or <see langword="null"/> when it does not exist.</returns>
    Task<T?> GetByIdAsync(Guid id,
        CancellationToken cancellationToken);

    /// <summary>Adds the entity to the unit of work. Nothing is written before <see cref="IUnitOfWork.SaveChangesAsync"/>.</summary>
    /// <param name="entity">The entity to add.</param>
    void Add(T entity);
}
