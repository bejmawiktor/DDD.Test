using DDD.Domain.Events;
using DDD.Domain.Persistence;
using DDD.Test.Events;
using DDD.Test.Tests.Unit.Events.TestDoubles;
using DDD.Test.Tests.Unit.Persistence.TestDoubles;
using TUnit.Core;

namespace DDD.Test.Tests.Unit.Persistence;

[NotInParallel]
internal class InMemoryAsyncEventsUnitOfWorkTest
{
    [After(HookType.Test)]
    public void ClearEventManager()
    {
        EventManager.CurrentScope?.Dispose();
        EventManager.Instance.Dispatcher = null;
    }

    [Test]
    public async Task TestBeginTransactionAsync_WhenCalledTwice_ThenTransactionPerCallIsReturned()
    {
        UnitOfWorkStub unitOfWork = new();

        IAsyncEventsTransactionScope firstTransactionScope =
            await unitOfWork.BeginTransactionAsync();
        IAsyncEventsTransactionScope secondTransactionScope =
            await unitOfWork.BeginTransactionAsync();

        _ = await Assert.That(firstTransactionScope).IsNotSameReferenceAs(secondTransactionScope);
    }

    [Test]
    public async Task TestBeginTransactionAsync_WhenWritePathCommits_ThenEventsAreDispatched()
    {
        EventsContainer<EventStub> eventsContainer = new();
        UnitOfWorkStub unitOfWork = new(new CapturingEventDispatcher<EventStub>(eventsContainer));
        DtoStub dto = new(Guid.NewGuid(), "first");
        EventStub @event = new();

        await using (
            IAsyncEventsTransactionScope transactionScope = await unitOfWork.BeginTransactionAsync()
        )
        {
            using TransactionalEventsScope eventsScope = new(transactionScope);

            await unitOfWork.DtoStubsRepository.AddAsync(dto);

            EventManager.Instance.Notify(@event);

            await eventsScope.PublishAsync();
            await transactionScope.CompleteAsync();
        }

        using (Assert.Multiple())
        {
            _ = await Assert
                .That(await unitOfWork.DtoStubsRepository.GetAsync(dto.Id))
                .IsEqualTo(dto);
            _ = await Assert.That(eventsContainer.FirstEvent).IsSameReferenceAs(@event);
        }
    }

    [Test]
    public async Task TestBeginTransactionAsync_WhenWritePathRollsBack_ThenNoEventIsDispatched()
    {
        EventsContainer<EventStub> eventsContainer = new();
        UnitOfWorkStub unitOfWork = new(new CapturingEventDispatcher<EventStub>(eventsContainer));

        await using (
            IAsyncEventsTransactionScope transactionScope = await unitOfWork.BeginTransactionAsync()
        )
        {
            using TransactionalEventsScope eventsScope = new(transactionScope);

            EventManager.Instance.Notify(new EventStub());

            await eventsScope.PublishAsync();
        }

        _ = await Assert.That(eventsContainer.Events).IsEmpty();
    }

    [Test]
    public async Task TestBeginTransactionAsync_WhenTransactionCommits_ThenOnCompleteRuns()
    {
        int commits = 0;
        UnitOfWorkStub unitOfWork = new(onComplete: () => commits++);

        IAsyncEventsTransactionScope transactionScope = await unitOfWork.BeginTransactionAsync();

        await transactionScope.CompleteAsync();

        _ = await Assert.That(commits).IsEqualTo(1);
    }
}
