using DDD.Domain.Events;
using TUnit.Core;

namespace DDD.Test.Events;

/// <summary>
/// Routes to whichever dispatcher the running flow put in place.
/// <see cref="EventManager"/> holds one dispatcher for the whole process, so tests
/// running side by side would overwrite each other's. This one is installed there
/// once, and each test points it at its own dispatcher for the duration of its flow.
/// </summary>
public sealed class AmbientEventDispatcher : IEventDispatcher
{
    private static readonly AsyncLocal<IEventDispatcher?> current = new();

    /// <summary>
    /// Gets the single instance installed in <see cref="EventManager"/>.
    /// </summary>
    public static AmbientEventDispatcher Instance { get; } = new();

    /// <summary>
    /// Gets or sets the dispatcher of the current flow. Prefer
    /// <see cref="UseDispatcher(IEventDispatcher)"/>, which also carries the value
    /// into the test body when it is set in a hook.
    /// </summary>
    public static IEventDispatcher? Current
    {
        get => AmbientEventDispatcher.current.Value;
        set => AmbientEventDispatcher.current.Value = value;
    }

    private static IEventDispatcher? Fallback { get; set; }

    private AmbientEventDispatcher() { }

    /// <summary>
    /// Installs the router in <see cref="EventManager"/>, once per test assembly.
    /// </summary>
    /// <param name="fallback">
    /// The dispatcher used by flows that raise events outside a test, such as a data
    /// source seeding its cases. Without one, such a flow fails loudly rather than
    /// dispatching an event no test can see.
    /// </param>
    public static void Install(IEventDispatcher? fallback = null)
    {
        AmbientEventDispatcher.Fallback = fallback;

        EventManager.Instance.Dispatcher = AmbientEventDispatcher.Instance;
    }

    /// <summary>
    /// Points the router at <paramref name="dispatcher"/> for the current flow.
    /// </summary>
    /// <param name="dispatcher">The dispatcher the running test asserts on.</param>
    /// <exception cref="ArgumentNullException"><paramref name="dispatcher"/> is <see langword="null"/>.</exception>
    public static void UseDispatcher(IEventDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        AmbientEventDispatcher.Current = dispatcher;

        // A write to an AsyncLocal inside a hook does not reach the test body on its own.
        TestContext.Current?.AddAsyncLocalValues();
    }

    /// <inheritdoc/>
    public void Dispatch<TSpecificEvent>(TSpecificEvent @event)
        where TSpecificEvent : notnull, IEvent => AmbientEventDispatcher.Resolve().Dispatch(@event);

    /// <inheritdoc/>
    public Task DispatchAsync<TSpecificEvent>(TSpecificEvent @event)
        where TSpecificEvent : notnull, IEvent =>
        AmbientEventDispatcher.Resolve().DispatchAsync(@event);

    private static IEventDispatcher Resolve() =>
        AmbientEventDispatcher.Current
        ?? AmbientEventDispatcher.Fallback
        ?? throw new InvalidOperationException(
            "No event dispatcher is set for the current flow. "
                + "A test sets one through AmbientEventDispatcher.UseDispatcher."
        );
}
