using DDD.Domain.Events;
using DDD.Test.AspNetCore;
using DDD.Test.Events;
using DDD.Test.Tests.Unit.Events.TestDoubles;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using TUnit.Core;

namespace DDD.Test.Tests.Unit.AspNetCore;

[NotInParallel]
internal class AmbientDispatcherStartupFilterTest
{
    [After(HookType.Test)]
    public void ClearDispatchers()
    {
        AmbientEventDispatcher.Current = null;
        EventManager.Instance.Dispatcher = null;
    }

    [Test]
    public async Task TestConfigure_WhenRequestHandled_ThenItsHostsDispatcherReceivesEvents()
    {
        EventsContainer<EventStub> eventsContainer = new();
        AmbientEventDispatcher.Install();
        EventStub @event = new();

        await AmbientDispatcherStartupFilterTest.HandleRequestAsync(
            new AmbientDispatcherStartupFilter(_ => new CapturingEventDispatcher<EventStub>(
                eventsContainer
            )),
            () => EventManager.Instance.Notify(@event)
        );

        _ = await Assert.That(eventsContainer.FirstEvent).IsSameReferenceAs(@event);
    }

    [Test]
    public async Task TestConfigure_WhenRequestHandled_ThenDispatcherIsBuiltFromRequestServices()
    {
        IServiceProvider? requestServices = null;

        await AmbientDispatcherStartupFilterTest.HandleRequestAsync(
            new AmbientDispatcherStartupFilter(services =>
            {
                requestServices = services;

                return new DiscardingEventDispatcher();
            }),
            () => { }
        );

        _ = await Assert.That(requestServices).IsNotNull();
    }

    [Test]
    public async Task TestConstructor_WhenNullDispatcherFuncGiven_ThenArgumentNullExceptionIsThrown()
    {
        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            new AmbientDispatcherStartupFilter(null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("dispatcherFunc");
    }

    [Test]
    public async Task TestConfigure_WhenNullNextGiven_ThenArgumentNullExceptionIsThrown()
    {
        AmbientDispatcherStartupFilter filter = new(_ => new DiscardingEventDispatcher());

        ArgumentNullException? exception = Assert.Throws<ArgumentNullException>(() =>
            filter.Configure(null!)
        );

        _ = await Assert.That(exception!.ParamName).IsEqualTo("next");
    }

    private static async Task HandleRequestAsync(
        AmbientDispatcherStartupFilter filter,
        Action onRequest
    )
    {
        ServiceProvider serviceProvider = new ServiceCollection().BuildServiceProvider();
        ApplicationBuilder applicationBuilder = new(serviceProvider);

        filter.Configure(builder =>
            builder.Run(context =>
            {
                onRequest();

                return Task.CompletedTask;
            })
        )(applicationBuilder);

        DefaultHttpContext httpContext = new() { RequestServices = serviceProvider };

        await applicationBuilder.Build()(httpContext);
    }
}
