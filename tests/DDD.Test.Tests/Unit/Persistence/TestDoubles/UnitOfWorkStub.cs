using DDD.Domain.Events;
using DDD.Test.Persistence;

namespace DDD.Test.Tests.Unit.Persistence.TestDoubles;

public class UnitOfWorkStub(IEventDispatcher? dispatcher = null, Action? onComplete = null)
    : InMemoryAsyncEventsUnitOfWork(dispatcher, onComplete)
{
    public InMemoryDtoStubRepository DtoStubsRepository { get; } = new();
}
