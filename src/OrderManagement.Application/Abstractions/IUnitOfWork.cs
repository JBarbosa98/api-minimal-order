namespace OrderManagement.Application.Abstractions;

public interface IUnitOfWork
{
    /// <exception cref="ConcurrencyConflictException">Another request changed the same data first.</exception>
    Task SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>Drops pending changes so data can be loaded again after a conflict.</summary>
    void DiscardChanges();
}
