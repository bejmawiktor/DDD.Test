using DDD.Domain.Events;
using DDD.Domain.Persistence;
using DDD.Test.Events;
using DDD.Test.Persistence;
using DDD.Test.Tests.Unit.Events.TestDoubles;
using TUnit.Core;

namespace DDD.Test.Tests.Unit.Persistence;

[NotInParallel]
internal class InMemoryAsyncEventsTransactionScopeTest
{
    [After(HookType.Test)]
    public void ClearEventManager()
    {
        EventManager.CurrentScope?.Dispose();
        EventManager.Instance.Dispatcher = null;
    }

    [Test]
    public async Task TestCompleteAsync_WhenEventsPublished_ThenTheyAreDispatchedOnCommit()
    {
        EventsContainer<EventStub> eventsContainer = new();
        InMemoryAsyncEventsTransactionScope transactionScope = new(
            new CapturingEventDispatcher<EventStub>(eventsContainer)
        );
        EventStub @event = new();

        using (TransactionalEventsScope eventsScope = new(transactionScope))
        {
            EventManager.Instance.Notify(@event);

            await eventsScope.PublishAsync();

            _ = await Assert.That(eventsContainer.Events).IsEmpty();

            await transactionScope.CompleteAsync();
        }

        _ = await Assert.That(eventsContainer.FirstEvent).IsSameReferenceAs(@event);
    }

    [Test]
    public async Task TestCompleteAsync_WhenEventsPublished_ThenTheyAreDispatchedInOrder()
    {
        EventsContainer<EventStub> eventsContainer = new();
        InMemoryAsyncEventsTransactionScope transactionScope = new(
            new CapturingEventDispatcher<EventStub>(eventsContainer)
        );
        EventStub firstEvent = new();
        EventStub secondEvent = new();

        using (TransactionalEventsScope eventsScope = new(transactionScope))
        {
            EventManager.Instance.Notify(firstEvent);
            EventManager.Instance.Notify(secondEvent);

            await eventsScope.PublishAsync();
            await transactionScope.CompleteAsync();
        }

        _ = await Assert.That(eventsContainer.Events).IsEquivalentTo([firstEvent, secondEvent]);
    }

    [Test]
    public async Task TestDisposeAsync_WhenTransactionNotCompleted_ThenEventsAreDropped()
    {
        EventsContainer<EventStub> eventsContainer = new();
        InMemoryAsyncEventsTransactionScope transactionScope = new(
            new CapturingEventDispatcher<EventStub>(eventsContainer)
        );

        await using (transactionScope)
        {
            using TransactionalEventsScope eventsScope = new(transactionScope);

            EventManager.Instance.Notify(new EventStub());

            await eventsScope.PublishAsync();
        }

        _ = await Assert.That(eventsContainer.Events).IsEmpty();
    }

    [Test]
    public async Task TestPublishAsync_WhenTransactionCompleted_ThenInvalidOperationExceptionIsThrown()
    {
        InMemoryAsyncEventsTransactionScope transactionScope = new(
            new CapturingEventDispatcher<EventStub>(new EventsContainer<EventStub>())
        );

        using TransactionalEventsScope eventsScope = new(transactionScope);

        await transactionScope.CompleteAsync();

        EventManager.Instance.Notify(new EventStub());

        InvalidOperationException? exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await eventsScope.PublishAsync()
        );

        _ = await Assert
            .That(exception!.Message)
            .IsEqualTo("Events can't be published to a completed transaction.");
    }

    [Test]
    public async Task TestCompleteAsync_WhenCalledTwice_ThenInvalidOperationExceptionIsThrown()
    {
        InMemoryAsyncEventsTransactionScope transactionScope = new();

        await transactionScope.CompleteAsync();

        _ = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await transactionScope.CompleteAsync()
        );
    }

    [Test]
    public async Task TestCompleteAsync_WhenCommitted_ThenOnCompleteRuns()
    {
        bool committed = false;
        InMemoryAsyncEventsTransactionScope transactionScope = new(onComplete: () =>
            committed = true
        );

        await transactionScope.CompleteAsync();

        using (Assert.Multiple())
        {
            _ = await Assert.That(committed).IsTrue();
            _ = await Assert.That(transactionScope.IsCompleted).IsTrue();
        }
    }

    [Test]
    public async Task TestCompleteAsync_WhenNoDispatcherGiven_ThenEventManagersDispatcherReceivesEvents()
    {
        EventsContainer<EventStub> eventsContainer = new();
        InMemoryAsyncEventsTransactionScope transactionScope = new();
        EventStub @event = new();

        using (TransactionalEventsScope eventsScope = new(transactionScope))
        {
            EventManager.Instance.Notify(@event);

            await eventsScope.PublishAsync();

            EventManager.Instance.Dispatcher = new CapturingEventDispatcher<EventStub>(
                eventsContainer
            );

            await transactionScope.CompleteAsync();
        }

        _ = await Assert.That(eventsContainer.FirstEvent).IsSameReferenceAs(@event);
    }

    [Test]
    public async Task TestAttach_WhenNullEventsScopeGiven_ThenArgumentNullExceptionIsThrown()
    {
        InMemoryAsyncEventsTransactionScope transactionScope = new();

        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            transactionScope.Attach(null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("eventsScope");
    }
}
