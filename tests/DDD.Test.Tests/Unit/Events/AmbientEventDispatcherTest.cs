using DDD.Domain.Events;
using DDD.Test.Events;
using DDD.Test.Tests.Unit.Events.TestDoubles;
using TUnit.Core;

namespace DDD.Test.Tests.Unit.Events;

[NotInParallel]
internal class AmbientEventDispatcherTest
{
    [After(HookType.Test)]
    public void ClearDispatchers()
    {
        AmbientEventDispatcher.Current = null;
        AmbientEventDispatcher.Install();
        EventManager.Instance.Dispatcher = null;
    }

    [Test]
    public async Task TestInstall_WhenCalled_ThenEventManagerDispatchesThroughTheRouter()
    {
        AmbientEventDispatcher.Install();

        _ = await Assert
            .That(EventManager.Instance.Dispatcher)
            .IsSameReferenceAs(AmbientEventDispatcher.Instance);
    }

    [Test]
    public async Task TestDispatch_WhenDispatcherUsed_ThenEventGoesToIt()
    {
        EventsContainer<EventStub> eventsContainer = new();
        AmbientEventDispatcher.Install();
        AmbientEventDispatcher.UseDispatcher(
            new CapturingEventDispatcher<EventStub>(eventsContainer)
        );
        EventStub @event = new();

        EventManager.Instance.Notify(@event);

        _ = await Assert.That(eventsContainer.FirstEvent).IsSameReferenceAs(@event);
    }

    [Test]
    public async Task TestDispatch_WhenNoDispatcherUsed_ThenFallbackReceivesTheEvent()
    {
        EventsContainer<EventStub> fallbackEventsContainer = new();
        AmbientEventDispatcher.Install(
            new CapturingEventDispatcher<EventStub>(fallbackEventsContainer)
        );
        EventStub @event = new();

        EventManager.Instance.Notify(@event);

        _ = await Assert.That(fallbackEventsContainer.FirstEvent).IsSameReferenceAs(@event);
    }

    [Test]
    public async Task TestDispatch_WhenNeitherDispatcherNorFallbackSet_ThenInvalidOperationExceptionIsThrown()
    {
        AmbientEventDispatcher.Install();

        InvalidOperationException? exception = Assert.Throws<InvalidOperationException>(() =>
            AmbientEventDispatcher.Instance.Dispatch(new EventStub())
        );

        _ = await Assert
            .That(exception!.Message)
            .StartsWith("No event dispatcher is set for the current flow.");
    }

    [Test]
    public async Task TestUseDispatcher_WhenFlowsRunSideBySide_ThenEachOneKeepsItsOwnDispatcher()
    {
        AmbientEventDispatcher.Install();
        EventsContainer<EventStub> firstEventsContainer = new();
        EventsContainer<EventStub> secondEventsContainer = new();
        EventStub firstEvent = new();
        EventStub secondEvent = new();

        await Task.WhenAll(
            Task.Run(() =>
            {
                AmbientEventDispatcher.UseDispatcher(
                    new CapturingEventDispatcher<EventStub>(firstEventsContainer)
                );

                EventManager.Instance.Notify(firstEvent);
            }),
            Task.Run(() =>
            {
                AmbientEventDispatcher.UseDispatcher(
                    new CapturingEventDispatcher<EventStub>(secondEventsContainer)
                );

                EventManager.Instance.Notify(secondEvent);
            })
        );

        using (Assert.Multiple())
        {
            _ = await Assert.That(firstEventsContainer.Events).IsEquivalentTo([firstEvent]);
            _ = await Assert.That(secondEventsContainer.Events).IsEquivalentTo([secondEvent]);
        }
    }

    [Test]
    public async Task TestUseDispatcher_WhenNullDispatcherGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            AmbientEventDispatcher.UseDispatcher(null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("dispatcher");
    }
}
