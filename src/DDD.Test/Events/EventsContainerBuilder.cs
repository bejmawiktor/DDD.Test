using DDD.Domain.Events;

namespace DDD.Test.Events;

/// <summary>
/// Hands a test the container its events will land in, with the capturing dispatcher
/// already in place for the current flow.
/// </summary>
/// <typeparam name="TEvent">The event type the test watches.</typeparam>
public static class EventsContainerBuilder<TEvent>
    where TEvent : IEvent
{
    /// <summary>
    /// Gets a fresh container and points the ambient dispatcher at it. Requires
    /// <see cref="AmbientEventDispatcher.Install(IEventDispatcher?)"/> to have run for
    /// the assembly.
    /// </summary>
    public static EventsContainer<TEvent> Default
    {
        get
        {
            EventsContainer<TEvent> eventsContainer = new();

            AmbientEventDispatcher.UseDispatcher(
                new CapturingEventDispatcher<TEvent>(eventsContainer)
            );

            return eventsContainer;
        }
    }
}
