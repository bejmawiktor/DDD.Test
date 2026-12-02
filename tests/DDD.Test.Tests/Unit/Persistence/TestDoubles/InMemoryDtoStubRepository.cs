using DDD.Test.Persistence;

namespace DDD.Test.Tests.Unit.Persistence.TestDoubles;

public class InMemoryDtoStubRepository(IEnumerable<DtoStub>? dtos = null)
    : InMemoryDtoRepository<DtoStub, Guid>(dto => dto.Id, dtos)
{
    public new Task<IEnumerable<DtoStub>> GetManyAsync(IEnumerable<Guid> identifiers) =>
        base.GetManyAsync(identifiers);

    public Task<IEnumerable<DtoStub>> GetManyByNameAsync(string name) =>
        Task.FromResult(this.Dtos.Where(dto => dto.Name == name));
}
