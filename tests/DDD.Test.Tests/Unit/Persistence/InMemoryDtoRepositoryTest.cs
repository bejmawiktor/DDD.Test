using DDD.Test.Tests.Unit.Persistence.TestDoubles;

namespace DDD.Test.Tests.Unit.Persistence;

internal class InMemoryDtoRepositoryTest
{
    [Test]
    public async Task TestGetAsync_WhenDtoAdded_ThenItIsReturned()
    {
        InMemoryDtoStubRepository repository = new();
        DtoStub dto = new(Guid.NewGuid(), "first");

        await repository.AddAsync(dto);

        _ = await Assert.That(await repository.GetAsync(dto.Id)).IsEqualTo(dto);
    }

    [Test]
    public async Task TestGetAsync_WhenDtoNotStored_ThenNullIsReturned()
    {
        InMemoryDtoStubRepository repository = new();

        _ = await Assert.That(await repository.GetAsync(Guid.NewGuid())).IsNull();
    }

    [Test]
    public async Task TestConstructor_WhenDtosGiven_ThenTheyAreStored()
    {
        DtoStub dto = new(Guid.NewGuid(), "first");
        InMemoryDtoStubRepository repository = new([dto]);

        _ = await Assert.That(await repository.GetAsync(dto.Id)).IsEqualTo(dto);
    }

    [Test]
    public async Task TestAddAsync_WhenDtoWithSameIdentifierAdded_ThenInvalidOperationExceptionIsThrown()
    {
        DtoStub dto = new(Guid.NewGuid(), "first");
        InMemoryDtoStubRepository repository = new([dto]);

        InvalidOperationException? exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await repository.AddAsync(dto with { Name = "second" })
        );

        _ = await Assert.That(exception!.Message).Contains(dto.Id.ToString());
    }

    [Test]
    public async Task TestUpdateAsync_WhenDtoStored_ThenItIsReplaced()
    {
        DtoStub dto = new(Guid.NewGuid(), "first");
        InMemoryDtoStubRepository repository = new([dto]);
        DtoStub updatedDto = dto with { Name = "second" };

        await repository.UpdateAsync(updatedDto);

        _ = await Assert.That(await repository.GetAsync(dto.Id)).IsEqualTo(updatedDto);
    }

    [Test]
    public async Task TestUpdateAsync_WhenDtoNotStored_ThenInvalidOperationExceptionIsThrown()
    {
        InMemoryDtoStubRepository repository = new();

        InvalidOperationException? exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () =>
                await repository.UpdateAsync(new DtoStub(Guid.NewGuid(), "first"))
        );

        _ = await Assert.That(exception).IsNotNull();
    }

    [Test]
    public async Task TestRemoveAsync_WhenDtoStored_ThenItIsGone()
    {
        DtoStub dto = new(Guid.NewGuid(), "first");
        InMemoryDtoStubRepository repository = new([dto]);

        await repository.RemoveAsync(dto);

        _ = await Assert.That(await repository.GetAsync(dto.Id)).IsNull();
    }

    [Test]
    public async Task TestRemoveAsync_WhenDtoNotStored_ThenNothingHappens()
    {
        DtoStub dto = new(Guid.NewGuid(), "first");
        InMemoryDtoStubRepository repository = new([dto]);

        await repository.RemoveAsync(new DtoStub(Guid.NewGuid(), "second"));

        _ = await Assert.That(await repository.GetAsync(dto.Id)).IsEqualTo(dto);
    }

    [Test]
    public async Task TestGetManyAsync_WhenIdentifiersGiven_ThenStoredDtosAreReturned()
    {
        DtoStub firstDto = new(Guid.NewGuid(), "first");
        DtoStub secondDto = new(Guid.NewGuid(), "second");
        InMemoryDtoStubRepository repository = new([firstDto, secondDto]);

        IEnumerable<DtoStub> dtos = await repository.GetManyAsync([firstDto.Id, Guid.NewGuid()]);

        _ = await Assert.That(dtos).IsEquivalentTo([firstDto]);
    }

    [Test]
    public async Task TestDtos_WhenQueriedByDerivedRepository_ThenStoredDtosAreVisible()
    {
        DtoStub firstDto = new(Guid.NewGuid(), "first");
        DtoStub secondDto = new(Guid.NewGuid(), "first");
        InMemoryDtoStubRepository repository = new([firstDto, secondDto]);

        IEnumerable<DtoStub> dtos = await repository.GetManyByNameAsync("first");

        _ = await Assert.That(dtos).IsEquivalentTo([firstDto, secondDto]);
    }

    [Test]
    public async Task TestAddAsync_WhenNullDtoGiven_ThenArgumentNullExceptionIsThrown()
    {
        InMemoryDtoStubRepository repository = new();

        ArgumentNullException? exception = await Assert.ThrowsAsync<ArgumentNullException>(
            async () =>
                await repository.AddAsync(null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("dto");
    }
}
