using DDD.Domain.Events;

namespace DDD.Test.Events;

/// <summary>
/// Drops every event. It stands in where events are a side effect of building a case
/// rather than the thing under test — a data source seeding its cases through an
/// application service, for instance.
/// </summary>
public class DiscardingEventDispatcher : IEventDispatcher
{
    /// <inheritdoc/>
    public void Dispatch<TSpecificEvent>(TSpecificEvent @event)
        where TSpecificEvent : notnull, IEvent { }

    /// <inheritdoc/>
    public Task DispatchAsync<TSpecificEvent>(TSpecificEvent @event)
        where TSpecificEvent : notnull, IEvent => Task.CompletedTask;
}
