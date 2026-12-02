using DDD.Domain.Events;

namespace DDD.Test.Events;

/// <summary>
/// Dispatches into an <see cref="EventsContainer{TEvent}"/> instead of to handlers,
/// so a test asserts on the events themselves. Events of another type pass through
/// uncollected, which is what lets one test watch a single event type.
/// </summary>
/// <typeparam name="TEvent">The event type collected.</typeparam>
public class CapturingEventDispatcher<TEvent> : IEventDispatcher
    where TEvent : IEvent
{
    private EventsContainer<TEvent> EventsContainer { get; }

    /// <summary>
    /// Initializes a dispatcher collecting into <paramref name="eventsContainer"/>.
    /// </summary>
    /// <param name="eventsContainer">The container receiving the events.</param>
    /// <exception cref="ArgumentNullException"><paramref name="eventsContainer"/> is <see langword="null"/>.</exception>
    public CapturingEventDispatcher(EventsContainer<TEvent> eventsContainer)
    {
        ArgumentNullException.ThrowIfNull(eventsContainer);

        this.EventsContainer = eventsContainer;
    }

    /// <inheritdoc/>
    public void Dispatch<TSpecificEvent>(TSpecificEvent @event)
        where TSpecificEvent : notnull, IEvent => this.Capture(@event);

    /// <inheritdoc/>
    public Task DispatchAsync<TSpecificEvent>(TSpecificEvent @event)
        where TSpecificEvent : notnull, IEvent
    {
        this.Capture(@event);

        return Task.CompletedTask;
    }

    private void Capture<TSpecificEvent>(TSpecificEvent @event)
        where TSpecificEvent : notnull, IEvent
    {
        if (@event is TEvent collectedEvent)
        {
            this.EventsContainer.Add(collectedEvent);
        }
    }
}
