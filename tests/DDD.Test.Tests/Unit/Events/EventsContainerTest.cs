using DDD.Test.Events;
using DDD.Test.Tests.Unit.Events.TestDoubles;

namespace DDD.Test.Tests.Unit.Events;

internal class EventsContainerTest
{
    [Test]
    public async Task TestEvents_WhenEventsAdded_ThenTheyAreReturnedInOrder()
    {
        EventsContainer<EventStub> eventsContainer = new();
        EventStub firstEvent = new();
        EventStub secondEvent = new();

        eventsContainer.Add(firstEvent);
        eventsContainer.Add(secondEvent);

        _ = await Assert.That(eventsContainer.Events).IsEquivalentTo([firstEvent, secondEvent]);
    }

    [Test]
    public async Task TestEvents_WhenNothingAdded_ThenNoEventsAreReturned()
    {
        EventsContainer<EventStub> eventsContainer = new();

        using (Assert.Multiple())
        {
            _ = await Assert.That(eventsContainer.Events).IsEmpty();
            _ = await Assert.That(eventsContainer.FirstEvent).IsNull();
        }
    }

    [Test]
    public async Task TestFirstEvent_WhenEventsAdded_ThenFirstAddedEventIsReturned()
    {
        EventsContainer<EventStub> eventsContainer = new();
        EventStub firstEvent = new();

        eventsContainer.Add(firstEvent);
        eventsContainer.Add(new EventStub());

        _ = await Assert.That(eventsContainer.FirstEvent).IsSameReferenceAs(firstEvent);
    }

    [Test]
    public async Task TestAdd_WhenNullEventGiven_ThenArgumentNullExceptionIsThrown()
    {
        EventsContainer<EventStub> eventsContainer = new();

        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            eventsContainer.Add(null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("@event");
    }
}
