using DDD.Application.Persistence;
using DDD.Domain.Events;
using DDD.Domain.Persistence;

namespace DDD.Test.Persistence;

/// <summary>
/// A unit of work for unit tests, holding the transaction behaviour a service's own
/// in-memory unit of work would otherwise repeat. A service derives from it and adds
/// its repositories, which stay in memory and so need no transaction of their own —
/// what the scope keeps transactional are the events.
/// </summary>
public abstract class InMemoryAsyncEventsUnitOfWork : IAsyncEventsUnitOfWork, IAsyncDisposable
{
    private IEventDispatcher? Dispatcher { get; }
    private Action? OnComplete { get; }

    /// <summary>
    /// Initializes a unit of work.
    /// </summary>
    /// <param name="dispatcher">
    /// Receives a transaction's events when it commits. When <see langword="null"/>, the
    /// dispatcher of <see cref="EventManager"/> is used.
    /// </param>
    /// <param name="onComplete">
    /// Runs whenever a transaction commits, which is how a test observes that the write
    /// path got that far.
    /// </param>
    protected InMemoryAsyncEventsUnitOfWork(
        IEventDispatcher? dispatcher = null,
        Action? onComplete = null
    )
    {
        this.Dispatcher = dispatcher;
        this.OnComplete = onComplete;
    }

    /// <inheritdoc/>
    public Task<IAsyncEventsTransactionScope> BeginTransactionAsync() =>
        Task.FromResult<IAsyncEventsTransactionScope>(
            new InMemoryAsyncEventsTransactionScope(this.Dispatcher, this.OnComplete)
        );

    /// <inheritdoc/>
    public virtual ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
