using DDD.Domain.Events;
using DDD.Test.Events;
using DDD.Test.Tests.Unit.Events.TestDoubles;
using TUnit.Core;

namespace DDD.Test.Tests.Unit.Events;

[NotInParallel]
internal class EventsContainerBuilderTest
{
    [Before(HookType.Test)]
    public void InstallRouter() => AmbientEventDispatcher.Install();

    [After(HookType.Test)]
    public void ClearDispatchers()
    {
        AmbientEventDispatcher.Current = null;
        EventManager.Instance.Dispatcher = null;
    }

    [Test]
    public async Task TestDefault_WhenEventNotified_ThenItLandsInTheContainer()
    {
        EventsContainer<EventStub> eventsContainer = EventsContainerBuilder<EventStub>.Default;
        EventStub @event = new();

        EventManager.Instance.Notify(@event);

        _ = await Assert.That(eventsContainer.FirstEvent).IsSameReferenceAs(@event);
    }

    [Test]
    public async Task TestDefault_WhenOtherEventNotified_ThenContainerStaysEmpty()
    {
        EventsContainer<EventStub> eventsContainer = EventsContainerBuilder<EventStub>.Default;

        EventManager.Instance.Notify(new OtherEventStub());

        _ = await Assert.That(eventsContainer.Events).IsEmpty();
    }

    [Test]
    public async Task TestDefault_WhenReadTwice_ThenFreshContainerIsReturned()
    {
        EventsContainer<EventStub> firstEventsContainer = EventsContainerBuilder<EventStub>.Default;
        EventsContainer<EventStub> secondEventsContainer =
            EventsContainerBuilder<EventStub>.Default;

        EventManager.Instance.Notify(new EventStub());

        using (Assert.Multiple())
        {
            _ = await Assert.That(firstEventsContainer).IsNotSameReferenceAs(secondEventsContainer);
            _ = await Assert.That(firstEventsContainer.Events).IsEmpty();
            _ = await Assert.That(secondEventsContainer.Events).HasCount(1);
        }
    }
}
