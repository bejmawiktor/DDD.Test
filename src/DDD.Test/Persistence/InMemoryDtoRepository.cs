using DDD.Application.Persistence;

namespace DDD.Test.Persistence;

/// <summary>
/// A dictionary-backed <see cref="IAsyncDtoRepository{TDto, TDtoIdentifier}"/> for unit
/// tests: a fake that behaves like the store rather than a mock that counts calls.
/// A service's repository derives from it and adds the queries its use cases need,
/// reading the stored records through <see cref="Dtos"/>.
/// </summary>
/// <typeparam name="TDto">The record the repository round-trips.</typeparam>
/// <typeparam name="TDtoIdentifier">The record's identifier.</typeparam>
public abstract class InMemoryDtoRepository<TDto, TDtoIdentifier>
    : IAsyncDtoRepository<TDto, TDtoIdentifier>
    where TDto : notnull
    where TDtoIdentifier : notnull
{
    private Dictionary<TDtoIdentifier, TDto> Data { get; }
    private Func<TDto, TDtoIdentifier> IdentifierSelector { get; }

    /// <summary>
    /// Gets every stored record, which is what a derived repository queries over.
    /// </summary>
    protected IEnumerable<TDto> Dtos => this.Data.Values;

    /// <summary>
    /// Initializes a repository holding <paramref name="dtos"/>.
    /// </summary>
    /// <param name="identifierSelector">Reads a record's identifier.</param>
    /// <param name="dtos">The records the repository starts with.</param>
    /// <exception cref="ArgumentNullException"><paramref name="identifierSelector"/> is <see langword="null"/>.</exception>
    protected InMemoryDtoRepository(
        Func<TDto, TDtoIdentifier> identifierSelector,
        IEnumerable<TDto>? dtos = null
    )
    {
        ArgumentNullException.ThrowIfNull(identifierSelector);

        this.IdentifierSelector = identifierSelector;
        this.Data = dtos is not null
            ? dtos.ToDictionary(identifierSelector)
            : new Dictionary<TDtoIdentifier, TDto>();
    }

    /// <inheritdoc/>
    public virtual Task<TDto?> GetAsync(TDtoIdentifier identifier)
    {
        ArgumentNullException.ThrowIfNull(identifier);

        return Task.FromResult(this.Data.GetValueOrDefault(identifier));
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// A record with the same identifier is already stored, which is what the store's
    /// primary key would reject.
    /// </exception>
    public virtual Task AddAsync(TDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        TDtoIdentifier identifier = this.IdentifierSelector(dto);

        if (!this.Data.TryAdd(identifier, dto))
        {
            throw new InvalidOperationException(
                $"Dto with identifier {identifier} is already added."
            );
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    /// <exception cref="InvalidOperationException">
    /// No record with that identifier is stored, the same way a store rejects an update
    /// of a row that is gone.
    /// </exception>
    public virtual Task UpdateAsync(TDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        TDtoIdentifier identifier = this.IdentifierSelector(dto);

        if (!this.Data.ContainsKey(identifier))
        {
            throw new InvalidOperationException($"Dto with identifier {identifier} is not stored.");
        }

        this.Data[identifier] = dto;

        return Task.CompletedTask;
    }

    /// <inheritdoc/>
    /// <remarks>Removing a record that is not stored does nothing.</remarks>
    public virtual Task RemoveAsync(TDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);

        _ = this.Data.Remove(this.IdentifierSelector(dto));

        return Task.CompletedTask;
    }

    /// <summary>
    /// Gets the stored records with the given identifiers, skipping the ones that are
    /// not stored. A derived repository exposes it under the name its port declares.
    /// </summary>
    /// <param name="identifiers">The identifiers to look up.</param>
    /// <returns>The records found, in storage order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="identifiers"/> is <see langword="null"/>.</exception>
    protected Task<IEnumerable<TDto>> GetManyAsync(IEnumerable<TDtoIdentifier> identifiers)
    {
        ArgumentNullException.ThrowIfNull(identifiers);

        HashSet<TDtoIdentifier> requestedIdentifiers = [.. identifiers];

        return Task.FromResult(
            this.Data.Where(pair => requestedIdentifiers.Contains(pair.Key))
                .Select(pair => pair.Value)
        );
    }
}
