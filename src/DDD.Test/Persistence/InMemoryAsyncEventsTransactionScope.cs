using DDD.Domain.Events;
using DDD.Domain.Persistence;
using Utils.Disposable;

namespace DDD.Test.Persistence;

/// <summary>
/// A transaction scope for unit tests that keeps the guarantee the real one gives: the
/// events a <see cref="TransactionalEventsScope"/> publishes into it are held until
/// <see cref="CompleteAsync"/> commits, and dropped when the scope is disposed without
/// completing.
/// </summary>
public sealed class InMemoryAsyncEventsTransactionScope : IAsyncEventsTransactionScope
{
    private List<Func<Task>> PendingDispatches { get; } = [];
    private IAsyncDispatcher<IEvent>? Dispatcher { get; }
    private Action? OnComplete { get; }

    /// <summary>
    /// Gets a value indicating whether the transaction has been committed or disposed.
    /// </summary>
    public bool IsCompleted { get; private set; }

    /// <summary>
    /// Initializes a scope.
    /// </summary>
    /// <param name="dispatcher">
    /// Receives the held events on commit. When <see langword="null"/>, the dispatcher
    /// of <see cref="EventManager"/> is used, read at commit time so a test that
    /// installs one later still gets the events.
    /// </param>
    /// <param name="onComplete">Runs when the transaction commits, before the events are dispatched.</param>
    public InMemoryAsyncEventsTransactionScope(
        IEventDispatcher? dispatcher = null,
        Action? onComplete = null
    )
    {
        this.Dispatcher = dispatcher;
        this.OnComplete = onComplete;
    }

    /// <inheritdoc/>
    public void Attach(TransactionalEventsScope eventsScope)
    {
        ArgumentNullException.ThrowIfNull(eventsScope);

        eventsScope.AttachDispatcher(new BufferingEventDispatcher(this));
    }

    /// <summary>
    /// Commits the transaction and dispatches every held event, in the order they were
    /// published.
    /// </summary>
    /// <returns>A task that completes once every event has been dispatched.</returns>
    /// <exception cref="InvalidOperationException">
    /// The transaction is already completed, or events are held with no dispatcher to
    /// take them.
    /// </exception>
    public async Task CompleteAsync()
    {
        this.ThrowIfCompleted();

        this.OnComplete?.Invoke();

        this.IsCompleted = true;

        foreach (Func<Task> dispatch in this.PendingDispatches)
        {
            await dispatch();
        }

        this.PendingDispatches.Clear();
    }

    /// <summary>
    /// Rolls the transaction back: the held events are dropped.
    /// </summary>
    /// <returns>A completed task.</returns>
    public ValueTask DisposeAsync()
    {
        this.IsCompleted = true;

        this.PendingDispatches.Clear();

        return ValueTask.CompletedTask;
    }

    private void ThrowIfCompleted()
    {
        if (this.IsCompleted)
        {
            throw new InvalidOperationException(
                "Events can't be published to a completed transaction."
            );
        }
    }

    private IAsyncDispatcher<IEvent> ResolveDispatcher() =>
        this.Dispatcher
        ?? EventManager.Instance.Dispatcher
        ?? throw new InvalidOperationException("Dispatcher is uninitialized.");

    private sealed class BufferingEventDispatcher(
        InMemoryAsyncEventsTransactionScope transactionScope
    ) : IAsyncTransactionalEventDispatcher
    {
        private InMemoryAsyncEventsTransactionScope TransactionScope { get; } = transactionScope;

        public Task DispatchAsync<TEvent>(TEvent @event)
            where TEvent : notnull, IEvent
        {
            this.TransactionScope.ThrowIfCompleted();

            this.TransactionScope.PendingDispatches.Add(() =>
                this.TransactionScope.ResolveDispatcher().DispatchAsync(@event)
            );

            return Task.CompletedTask;
        }
    }
}
