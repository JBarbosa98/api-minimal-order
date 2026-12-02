using Microsoft.EntityFrameworkCore;
using OrderManagement.Application.Abstractions;

namespace OrderManagement.Infrastructure.Persistence;

internal sealed class UnitOfWork(OrderDbContext context) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(exception);
        }
    }

    public void DiscardChanges() => context.ChangeTracker.Clear();
}
