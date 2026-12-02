using OrderManagement.Application.Abstractions;

namespace OrderManagement.UnitTests.Fakes;

public sealed class FakeUnitOfWork : IUnitOfWork
{
    private readonly HashSet<int> _conflictingAttempts = [];
    private Action? _onConflict;

    public int SaveAttempts { get; private set; }

    public int SuccessfulSaves { get; private set; }

    public int DiscardCount { get; private set; }

    /// <summary>Makes the given save attempt (1-based) throw a concurrency conflict, after running <paramref name="onConflict"/>.</summary>
    public FakeUnitOfWork ConflictOnAttempt(int attempt, Action? onConflict = null)
    {
        _conflictingAttempts.Add(attempt);
        _onConflict = onConflict;
        return this;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveAttempts++;
        if (_conflictingAttempts.Contains(SaveAttempts))
        {
            _onConflict?.Invoke();
            throw new ConcurrencyConflictException();
        }

        SuccessfulSaves++;
        return Task.CompletedTask;
    }

    public void DiscardChanges() => DiscardCount++;
}
