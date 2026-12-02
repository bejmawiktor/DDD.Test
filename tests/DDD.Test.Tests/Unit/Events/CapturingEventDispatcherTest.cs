using DDD.Test.Events;
using DDD.Test.Tests.Unit.Events.TestDoubles;

namespace DDD.Test.Tests.Unit.Events;

internal class CapturingEventDispatcherTest
{
    [Test]
    public async Task TestDispatch_WhenWatchedEventGiven_ThenItIsCollected()
    {
        EventsContainer<EventStub> eventsContainer = new();
        CapturingEventDispatcher<EventStub> dispatcher = new(eventsContainer);
        EventStub @event = new();

        dispatcher.Dispatch(@event);

        _ = await Assert.That(eventsContainer.FirstEvent).IsSameReferenceAs(@event);
    }

    [Test]
    public async Task TestDispatchAsync_WhenWatchedEventGiven_ThenItIsCollected()
    {
        EventsContainer<EventStub> eventsContainer = new();
        CapturingEventDispatcher<EventStub> dispatcher = new(eventsContainer);
        EventStub @event = new();

        await dispatcher.DispatchAsync(@event);

        _ = await Assert.That(eventsContainer.FirstEvent).IsSameReferenceAs(@event);
    }

    [Test]
    public async Task TestDispatch_WhenOtherEventGiven_ThenItIsNotCollected()
    {
        EventsContainer<EventStub> eventsContainer = new();
        CapturingEventDispatcher<EventStub> dispatcher = new(eventsContainer);

        dispatcher.Dispatch(new OtherEventStub());

        _ = await Assert.That(eventsContainer.Events).IsEmpty();
    }

    [Test]
    public async Task TestConstructor_WhenNullEventsContainerGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            new CapturingEventDispatcher<EventStub>(null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("eventsContainer");
    }
}
