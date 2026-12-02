using DDD.Domain.Events;
using DDD.Test.Events;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace DDD.Test.AspNetCore;

/// <summary>
/// Points the ambient dispatcher at the host serving the request. Tests running side by
/// side each start a host of their own, and every one of them writes its dispatcher into
/// <see cref="EventManager"/>, which is global — so the last host to start would receive
/// everyone's events. The request pipeline also does not run on the test's execution
/// context, so the test cannot set the ambient dispatcher itself.
/// </summary>
/// <remarks>
/// Register it in the test host, and have the host's own composite dispatcher resolve
/// <see cref="AmbientEventDispatcher.Instance"/> from the container: every host then
/// installs the same router, and the request decides whose bus the events belong to.
/// </remarks>
public class AmbientDispatcherStartupFilter : IStartupFilter
{
    private Func<IServiceProvider, IEventDispatcher> DispatcherFunc { get; }

    /// <summary>
    /// Initializes a filter resolving the request's dispatcher with
    /// <paramref name="dispatcherFunc"/>.
    /// </summary>
    /// <param name="dispatcherFunc">
    /// Builds the dispatcher of the host serving the request, from that request's
    /// services.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="dispatcherFunc"/> is <see langword="null"/>.</exception>
    public AmbientDispatcherStartupFilter(Func<IServiceProvider, IEventDispatcher> dispatcherFunc)
    {
        ArgumentNullException.ThrowIfNull(dispatcherFunc);

        this.DispatcherFunc = dispatcherFunc;
    }

    /// <inheritdoc/>
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        ArgumentNullException.ThrowIfNull(next);

        return builder =>
        {
            _ = builder.Use(
                (context, nextMiddleware) =>
                {
                    AmbientEventDispatcher.Current = this.DispatcherFunc(context.RequestServices);

                    return nextMiddleware(context);
                }
            );

            next(builder);
        };
    }
}
