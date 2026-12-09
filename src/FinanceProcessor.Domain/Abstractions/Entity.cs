namespace FinanceProcessor.Domain.Abstractions;

/// <summary>
/// Base of every persisted entity: the identity and the audit columns. Entities compare by reference, the default
/// that Entity Framework Core expects for tracked instances.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ModifiedAt { get; set; }

    /// <summary>
    /// Soft delete: a deleted entity stays in the database and is hidden from every query. Removing an entity through
    /// Entity Framework Core sets this flag instead of deleting the row.
    /// </summary>
    public bool IsDeleted { get; set; }
}
