using DDD.Domain.Events;

namespace DDD.Test.Events;

/// <summary>
/// Collects the events a test caused, in the order they were dispatched, so an
/// assertion reads them instead of counting calls on a mock.
/// </summary>
/// <typeparam name="TEvent">The event type collected.</typeparam>
public class EventsContainer<TEvent>
    where TEvent : IEvent
{
    private readonly List<TEvent> events;

    /// <summary>
    /// Gets every collected event, in dispatch order.
    /// </summary>
    public IReadOnlyCollection<TEvent> Events => this.events.AsReadOnly();

    /// <summary>
    /// Gets the first collected event, or <see langword="null"/> when nothing was
    /// dispatched.
    /// </summary>
    public TEvent? FirstEvent => this.events.FirstOrDefault();

    /// <summary>
    /// Initializes a new, empty container.
    /// </summary>
    public EventsContainer()
    {
        this.events = [];
    }

    /// <summary>
    /// Collects an event.
    /// </summary>
    /// <param name="event">The event to collect.</param>
    /// <exception cref="ArgumentNullException"><paramref name="event"/> is <see langword="null"/>.</exception>
    public void Add(TEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);

        this.events.Add(@event);
    }
}
