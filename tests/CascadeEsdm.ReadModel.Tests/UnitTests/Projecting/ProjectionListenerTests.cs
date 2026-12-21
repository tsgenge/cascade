using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.Serialisation;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.ReadModel.Composition;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Projecting;

public class ProjectionListenerTests
{
    private readonly JsonSerializerOptions _serializerOptions = DefaultSerialisationSettings.UsingTypeQualifiedName();

    [Fact]
    public async Task StartAsync_StartsEveryReceiver()
    {
        var (listener, firstReceiver, secondReceiver, _, _) = CreateListenerWithTwoEndpoints();

        await listener.StartAsync(CancellationToken.None);

        await firstReceiver.Received(1).StartAsync(Arg.Any<Func<Message, CancellationToken, Task>>(),
            Arg.Any<CancellationToken>());
        await secondReceiver.Received(1).StartAsync(Arg.Any<Func<Message, CancellationToken, Task>>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task StartAsync_WhenLaterReceiverFails_StopsAlreadyStartedReceivers()
    {
        var (listener, firstReceiver, secondReceiver, _, _) = CreateListenerWithTwoEndpoints();
        var failure = new InvalidOperationException("start failed");
        secondReceiver.StartAsync(Arg.Any<Func<Message, CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(failure);

        var act = () => listener.StartAsync(CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("start failed");
        await firstReceiver.Received(1).StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StopAsync_StopsEveryReceiver()
    {
        var (listener, firstReceiver, secondReceiver, _, _) = CreateListenerWithTwoEndpoints();
        using var cts = new CancellationTokenSource();

        await listener.StopAsync(cts.Token);

        await firstReceiver.Received(1).StopAsync(cts.Token);
        await secondReceiver.Received(1).StopAsync(cts.Token);
    }

    [Fact]
    public async Task StopAsync_WhenStopThrowsSynchronously_StillStopsEveryReceiverAndThrows()
    {
        var (listener, firstReceiver, secondReceiver, _, _) = CreateListenerWithTwoEndpoints();
        var failure = new InvalidOperationException("stop failed");
        firstReceiver.StopAsync(Arg.Any<CancellationToken>()).Throws(failure);

        var act = () => listener.StopAsync(CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("stop failed");
        await firstReceiver.Received(1).StopAsync(CancellationToken.None);
        await secondReceiver.Received(1).StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StopAsync_WhenMultipleStopsFail_ThrowsAggregateExceptionAfterStoppingEveryReceiver()
    {
        var (listener, firstReceiver, secondReceiver, _, _) = CreateListenerWithTwoEndpoints();
        var firstFailure = new InvalidOperationException("first stop failed");
        var secondFailure = new InvalidOperationException("second stop failed");
        firstReceiver.StopAsync(Arg.Any<CancellationToken>()).Throws(firstFailure);
        secondReceiver.StopAsync(Arg.Any<CancellationToken>()).Throws(secondFailure);

        var act = () => listener.StopAsync(CancellationToken.None);

        var assertion = await act.Should().ThrowAsync<AggregateException>();
        assertion.Which.InnerExceptions.Should().BeEquivalentTo([firstFailure, secondFailure]);
        await firstReceiver.Received(1).StopAsync(CancellationToken.None);
        await secondReceiver.Received(1).StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task StartAsync_WhenCleanupStopThrows_StillStopsEveryStartedReceiverAndAggregatesFailures()
    {
        var firstReceiver = Substitute.For<IMessageReceiver>();
        var secondReceiver = Substitute.For<IMessageReceiver>();
        var thirdReceiver = Substitute.For<IMessageReceiver>();
        var failingReceiver = Substitute.For<IMessageReceiver>();
        var listener = CreateListenerWithEndpoints(firstReceiver, secondReceiver, thirdReceiver, failingReceiver);
        var startFailure = new InvalidOperationException("start failed");
        var stopFailure = new InvalidOperationException("cleanup stop failed");
        failingReceiver.StartAsync(Arg.Any<Func<Message, CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(startFailure);
        thirdReceiver.StopAsync(Arg.Any<CancellationToken>()).Throws(stopFailure);

        var act = () => listener.StartAsync(CancellationToken.None);

        var assertion = await act.Should().ThrowAsync<AggregateException>()
            .WithMessage("*failed to start*could not be stopped cleanly*");
        assertion.Which.InnerExceptions.Should().Contain(startFailure);
        assertion.Which.InnerExceptions.Should().Contain(stopFailure);
        await firstReceiver.Received(1).StopAsync(CancellationToken.None);
        await secondReceiver.Received(1).StopAsync(CancellationToken.None);
        await thirdReceiver.Received(1).StopAsync(CancellationToken.None);
    }

    [Theory]
    [InlineData(ProjectionOutcome.Success)]
    [InlineData(ProjectionOutcome.Stale)]
    [InlineData(ProjectionOutcome.NotApplicable)]
    [InlineData(ProjectionOutcome.RecordNotFound)]
    public async Task HandleMessage_WhenProjectionOutcomeDoesNotFault_CompletesMessage(ProjectionOutcome outcome)
    {
        var projector = Substitute.For<IViewProjector<ProjectionViewA>>();
        projector.ProjectAsync(Arg.Any<EventEnvelope>())
            .Returns(Task.FromResult(new ProjectionResult<ProjectionViewA>(outcome)));
        var receiver = Substitute.For<IMessageReceiver>();
        var listener = CreateSingleListener(receiver, projector);
        var handler = await CaptureHandlerAsync(listener, receiver);
        var message = CreateValidMessage();

        await handler(message, CancellationToken.None);

        await receiver.Received(1).ApplyActionAsync(message, MessageAction.Complete, null,
            Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(ProjectionOutcome.Faulted)]
    [InlineData(ProjectionOutcome.Replay)]
    public async Task HandleMessage_WhenProjectionOutcomeCannotComplete_DeadLettersWithOutcomeReason(
        ProjectionOutcome outcome)
    {
        var projector = Substitute.For<IViewProjector<ProjectionViewA>>();
        projector.ProjectAsync(Arg.Any<EventEnvelope>())
            .Returns(Task.FromResult(new ProjectionResult<ProjectionViewA>(outcome)));
        var receiver = Substitute.For<IMessageReceiver>();
        var listener = CreateSingleListener(receiver, projector);
        var handler = await CaptureHandlerAsync(listener, receiver);
        var message = CreateValidMessage();

        await handler(message, CancellationToken.None);

        await receiver.Received(1).ApplyActionAsync(message, MessageAction.DeadLetter,
            Arg.Is<Exception>(ex => ex is ProjectionFailedException &&
                                    ex.Message.Contains(outcome.ToString()) &&
                                    ex.Message.Contains(nameof(ProjectionViewA))),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleMessage_InvokesMatchingProjectorWithDeserialisedEnvelope()
    {
        var projector = Substitute.For<IViewProjector<ProjectionViewA>>();
        projector.ProjectAsync(Arg.Any<EventEnvelope>())
            .Returns(Task.FromResult(new ProjectionResult<ProjectionViewA>(ProjectionOutcome.Success)));
        var receiver = Substitute.For<IMessageReceiver>();
        var listener = CreateSingleListener(receiver, projector);
        var handler = await CaptureHandlerAsync(listener, receiver);
        var envelope = CreateEnvelope();
        var message = CreateMessage(envelope);

        await handler(message, CancellationToken.None);

        await projector.Received(1).ProjectAsync(Arg.Is<EventEnvelope>(e => e.Id == envelope.Id &&
            e.Subject.Value == envelope.Subject.Value &&
            e.Event is ProjectionTestEvent));
    }

    [Fact]
    public async Task HandleMessage_WhenProjectorThrows_DeadLettersWithThrownExceptionInReasonChain()
    {
        var projectorException = new InvalidOperationException("projection failed");
        var projector = Substitute.For<IViewProjector<ProjectionViewA>>();
        projector.ProjectAsync(Arg.Any<EventEnvelope>()).ThrowsAsync(projectorException);
        var receiver = Substitute.For<IMessageReceiver>();
        var listener = CreateSingleListener(receiver, projector);
        var handler = await CaptureHandlerAsync(listener, receiver);
        var message = CreateValidMessage();

        await handler(message, CancellationToken.None);

        await receiver.Received(1).ApplyActionAsync(message, MessageAction.DeadLetter,
            Arg.Is<Exception>(ex => ex is ProjectionFailedException &&
                                    ex.Message == $"Projection for view {nameof(ProjectionViewA)} failed." &&
                                    ex.InnerException == projectorException),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleMessage_WhenProjectorIsScoped_CreatesANewScopePerMessage()
    {
        var instances = new List<ScopedTrackingProjector>();
        var services = new ServiceCollection();
        services.AddScoped<IViewProjector<ProjectionViewA>>(_ =>
        {
            var projector = new ScopedTrackingProjector();
            lock (instances) {
                instances.Add(projector);
            }
            return projector;
        });
        using var provider = services.BuildServiceProvider();
        var receiver = Substitute.For<IMessageReceiver>();
        var endpoint = new ProjectionListenerEndpoint<ProjectionViewA>(receiver, nameof(ProjectionViewA));
        var listener = new ProjectionListener(provider.GetRequiredService<IServiceScopeFactory>(), [endpoint],
            _serializerOptions);
        var handler = await CaptureHandlerAsync(listener, receiver);

        await handler(CreateValidMessage(), CancellationToken.None);
        await handler(CreateValidMessage(), CancellationToken.None);

        instances.Should().HaveCount(2);
        instances.Select(projector => projector.ProjectCalls).Should().Equal(1, 1);
        await receiver.Received(2).ApplyActionAsync(Arg.Any<Message>(), MessageAction.Complete, null,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleMessage_WhenProjectorDependencyIsAsyncOnlyDisposable_DisposesItAndCompletesOnce()
    {
        var dependencies = new List<AsyncOnlyDependency>();
        var services = new ServiceCollection();
        services.AddScoped(_ =>
        {
            var dependency = new AsyncOnlyDependency();
            dependencies.Add(dependency);
            return dependency;
        });
        services.AddScoped<IViewProjector<ProjectionViewA>, AsyncDependencyProjector>();
        using var provider = services.BuildServiceProvider();
        var receiver = Substitute.For<IMessageReceiver>();
        var endpoint = new ProjectionListenerEndpoint<ProjectionViewA>(receiver, nameof(ProjectionViewA));
        var listener = new ProjectionListener(provider.GetRequiredService<IServiceScopeFactory>(), [endpoint],
            _serializerOptions);
        var handler = await CaptureHandlerAsync(listener, receiver);
        var message = CreateValidMessage();

        await handler(message, CancellationToken.None);

        dependencies.Should().ContainSingle();
        dependencies[0].DisposeAsyncCalls.Should().Be(1);
        await receiver.Received(1).ApplyActionAsync(message, MessageAction.Complete, null,
            Arg.Any<CancellationToken>());
        await receiver.DidNotReceive().ApplyActionAsync(message, MessageAction.DeadLetter,
            Arg.Any<Exception>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleMessage_WhenCustomSerialisationSettingsSupplied_UsesThem()
    {
        var serializerOptions = new JsonSerializerOptions(DefaultSerialisationSettings.UsingTypeQualifiedName());
        serializerOptions.Converters.Add(new ThrowingEventEnvelopeConverter());
        var receiver = Substitute.For<IMessageReceiver>();
        var receiverFactory = Substitute.For<IMessageReceiverFactory>();
        receiverFactory.CreateReceiver("events", nameof(ProjectionViewA)).Returns(receiver);
        var projector = Substitute.For<IViewProjector<ProjectionViewA>>();
        var services = new ServiceCollection();
        services.AddSingleton(receiverFactory);
        services.AddSingleton(projector);
        var builder = new ProjectionListenerBuilder(services);
        builder.WithTopic("events")
            .WithSerialisationSettings(serializerOptions)
            .AddView<ProjectionViewA>()
            .Build();
        using var provider = services.BuildServiceProvider();
        var hostedService = provider.GetServices<Microsoft.Extensions.Hosting.IHostedService>()
            .Should().ContainSingle().Subject;
        var handler = CaptureHandler(receiver);
        await hostedService.StartAsync(CancellationToken.None);

        await handler(CreateValidMessage(), CancellationToken.None);

        await receiver.Received(1).ApplyActionAsync(Arg.Any<Message>(), MessageAction.DeadLetter,
            Arg.Is<Exception>(ex => ex.ToString().Contains(ThrowingEventEnvelopeConverter.MarkerMessage)),
            Arg.Any<CancellationToken>());
        await projector.DidNotReceive().ProjectAsync(Arg.Any<EventEnvelope>());
    }

    [Fact]
    public async Task HandleMessage_WhenProjectorResolutionFails_DeadLettersWithResolutionExceptionInReasonChain()
    {
        var services = new ServiceCollection();
        using var provider = services.BuildServiceProvider();
        var receiver = Substitute.For<IMessageReceiver>();
        var endpoint = new ProjectionListenerEndpoint<ProjectionViewA>(receiver, nameof(ProjectionViewA));
        var listener = new ProjectionListener(provider.GetRequiredService<IServiceScopeFactory>(), [endpoint],
            _serializerOptions);
        var handler = await CaptureHandlerAsync(listener, receiver);
        var message = CreateValidMessage();

        await handler(message, CancellationToken.None);

        await receiver.Received(1).ApplyActionAsync(message, MessageAction.DeadLetter,
            Arg.Is<Exception>(ex => ex is ProjectionFailedException &&
                                    ex.InnerException is InvalidOperationException &&
                                    ex.InnerException.Message.Contains(nameof(IViewProjector<ProjectionViewA>))),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleMessage_WhenBodyIsInvalidJson_DeadLettersMessage()
    {
        var projector = Substitute.For<IViewProjector<ProjectionViewA>>();
        var receiver = Substitute.For<IMessageReceiver>();
        var listener = CreateSingleListener(receiver, projector);
        var handler = await CaptureHandlerAsync(listener, receiver);
        var message = new Message("not-json", new Dictionary<string, object>());

        await handler(message, CancellationToken.None);

        await receiver.Received(1).ApplyActionAsync(message, MessageAction.DeadLetter,
            Arg.Is<Exception>(ex => ex is ProjectionFailedException && ex.InnerException is JsonException),
            Arg.Any<CancellationToken>());
        await projector.DidNotReceive().ProjectAsync(Arg.Any<EventEnvelope>());
    }

    [Fact]
    public async Task HandleMessage_WhenEnvelopeDeserialisesNull_DeadLettersMessage()
    {
        var projector = Substitute.For<IViewProjector<ProjectionViewA>>();
        var receiver = Substitute.For<IMessageReceiver>();
        var listener = CreateSingleListener(receiver, projector);
        var handler = await CaptureHandlerAsync(listener, receiver);
        var message = new Message("null", new Dictionary<string, object>());

        await handler(message, CancellationToken.None);

        await receiver.Received(1).ApplyActionAsync(message, MessageAction.DeadLetter,
            Arg.Is<Exception>(ex => ex is ProjectionFailedException && ex.InnerException is JsonException),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleMessage_WhenOneProjectorThrows_OtherReceiverPipelineStillProjects()
    {
        var (listener, firstReceiver, secondReceiver, firstHandler, secondHandler) =
            await CreateStartedListenersWithFailingFirstProjector();
        var firstMessage = CreateValidMessage();
        var secondMessage = CreateValidMessage();

        await firstHandler(firstMessage, CancellationToken.None);
        await secondHandler(secondMessage, CancellationToken.None);

        await firstReceiver.Received(1).ApplyActionAsync(firstMessage, MessageAction.DeadLetter,
            Arg.Any<Exception>(), Arg.Any<CancellationToken>());
        await secondReceiver.Received(1).ApplyActionAsync(secondMessage, MessageAction.Complete,
            null, Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Constructor_WhenEndpointsEmpty_ThrowsArgumentException()
    {
        var services = new ServiceCollection().BuildServiceProvider();
        var scopeFactory = services.GetRequiredService<IServiceScopeFactory>();

        var act = () => new ProjectionListener(scopeFactory, [], _serializerOptions);

        act.Should().Throw<ArgumentException>().WithMessage("*At least one projection endpoint*");
    }

    [Fact]
    public void Constructor_WhenArgumentsNull_ThrowsArgumentNullException()
    {
        var endpoint = new ProjectionListenerEndpoint<ProjectionViewA>(Substitute.For<IMessageReceiver>(), "sub");
        var services = new ServiceCollection().BuildServiceProvider();
        var scopeFactory = services.GetRequiredService<IServiceScopeFactory>();

        var nullScopeFactory = () => new ProjectionListener(null!, [endpoint], _serializerOptions);
        var nullEndpoints = () => new ProjectionListener(scopeFactory, null!, _serializerOptions);
        var nullOptions = () => new ProjectionListener(scopeFactory, [endpoint], null!);

        nullScopeFactory.Should().Throw<ArgumentNullException>();
        nullEndpoints.Should().Throw<ArgumentNullException>();
        nullOptions.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public async Task Endpoint_WhenProjecting_ReturnsOutcomeAndMessage()
    {
        var projector = Substitute.For<IViewProjector<ProjectionViewA>>();
        projector.ProjectAsync(Arg.Any<EventEnvelope>())
            .Returns(Task.FromResult(new ProjectionResult<ProjectionViewA>(ProjectionOutcome.NotApplicable)));
        var services = new ServiceCollection();
        services.AddSingleton(projector);
        using var provider = services.BuildServiceProvider();
        var endpoint = new ProjectionListenerEndpoint<ProjectionViewA>(Substitute.For<IMessageReceiver>(), "sub");

        var result = await endpoint.ProjectAsync(provider, CreateEnvelope());

        result.Outcome.Should().Be(ProjectionOutcome.NotApplicable);
        result.Message.Should().Contain("not applicable");
    }

    [Fact]
    public void Endpoint_WhenSubscriptionWhitespace_ThrowsArgumentException()
    {
        var act = () => new ProjectionListenerEndpoint<ProjectionViewA>(Substitute.For<IMessageReceiver>(), " ");

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Endpoint_WhenReceiverNull_ThrowsArgumentNullException()
    {
        var act = () => new TestEndpoint(null!, "sub", typeof(ProjectionViewA));

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Endpoint_WhenSubscriptionNull_ThrowsArgumentException()
    {
        var act = () => new TestEndpoint(Substitute.For<IMessageReceiver>(), null!, typeof(ProjectionViewA));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Endpoint_WhenViewTypeNull_ThrowsArgumentNullException()
    {
        var act = () => new TestEndpoint(Substitute.For<IMessageReceiver>(), "sub", null!);

        act.Should().Throw<ArgumentNullException>();
    }

    private ProjectionListener CreateSingleListener(IMessageReceiver receiver,
        IViewProjector<ProjectionViewA> projector)
    {
        var services = new ServiceCollection();
        services.AddSingleton(projector);
        var provider = services.BuildServiceProvider();
        var endpoint = new ProjectionListenerEndpoint<ProjectionViewA>(receiver, nameof(ProjectionViewA));
        return new ProjectionListener(provider.GetRequiredService<IServiceScopeFactory>(), [endpoint],
            _serializerOptions);
    }

    private ProjectionListener CreateListenerWithEndpoints(params IMessageReceiver[] receivers)
    {
        var provider = new ServiceCollection().BuildServiceProvider();
        var endpoints = receivers
            .Select((receiver, index) => new TestEndpoint(receiver, $"sub-{index}", typeof(ProjectionViewA)))
            .Cast<ProjectionListenerEndpoint>()
            .ToArray();
        return new ProjectionListener(provider.GetRequiredService<IServiceScopeFactory>(), endpoints,
            _serializerOptions);
    }

    private (ProjectionListener Listener, IMessageReceiver FirstReceiver, IMessageReceiver SecondReceiver,
        ProjectionListenerEndpoint FirstEndpoint, ProjectionListenerEndpoint SecondEndpoint) CreateListenerWithTwoEndpoints()
    {
        var firstProjector = Substitute.For<IViewProjector<ProjectionViewA>>();
        var secondProjector = Substitute.For<IViewProjector<ProjectionViewB>>();
        var services = new ServiceCollection();
        services.AddSingleton(firstProjector);
        services.AddSingleton(secondProjector);
        var provider = services.BuildServiceProvider();
        var firstReceiver = Substitute.For<IMessageReceiver>();
        var secondReceiver = Substitute.For<IMessageReceiver>();
        var firstEndpoint = new ProjectionListenerEndpoint<ProjectionViewA>(firstReceiver, nameof(ProjectionViewA));
        var secondEndpoint = new ProjectionListenerEndpoint<ProjectionViewB>(secondReceiver, nameof(ProjectionViewB));
        var listener = new ProjectionListener(provider.GetRequiredService<IServiceScopeFactory>(),
            [firstEndpoint, secondEndpoint], _serializerOptions);
        return (listener, firstReceiver, secondReceiver, firstEndpoint, secondEndpoint);
    }

    private async Task<(ProjectionListener Listener, IMessageReceiver FirstReceiver, IMessageReceiver SecondReceiver,
        Func<Message, CancellationToken, Task> FirstHandler, Func<Message, CancellationToken, Task> SecondHandler)>
        CreateStartedListenersWithFailingFirstProjector()
    {
        var (listener, firstReceiver, secondReceiver, _, _) = CreateListenerWithTwoEndpoints();
        var firstProjector = Substitute.For<IViewProjector<ProjectionViewA>>();
        firstProjector.ProjectAsync(Arg.Any<EventEnvelope>()).ThrowsAsync(new InvalidOperationException("first failed"));
        var secondProjector = Substitute.For<IViewProjector<ProjectionViewB>>();
        secondProjector.ProjectAsync(Arg.Any<EventEnvelope>())
            .Returns(Task.FromResult(new ProjectionResult<ProjectionViewB>(ProjectionOutcome.Success)));

        var services = new ServiceCollection();
        services.AddSingleton(firstProjector);
        services.AddSingleton(secondProjector);
        var provider = services.BuildServiceProvider();
        var firstEndpoint = new ProjectionListenerEndpoint<ProjectionViewA>(firstReceiver, nameof(ProjectionViewA));
        var secondEndpoint = new ProjectionListenerEndpoint<ProjectionViewB>(secondReceiver, nameof(ProjectionViewB));
        listener = new ProjectionListener(provider.GetRequiredService<IServiceScopeFactory>(),
            [firstEndpoint, secondEndpoint], _serializerOptions);

        var firstHandler = CaptureHandler(firstReceiver);
        var secondHandler = CaptureHandler(secondReceiver);
        await listener.StartAsync(CancellationToken.None);
        return (listener, firstReceiver, secondReceiver, firstHandler, secondHandler);
    }

    private async Task<Func<Message, CancellationToken, Task>> CaptureHandlerAsync(ProjectionListener listener,
        IMessageReceiver receiver)
    {
        var captured = CaptureHandler(receiver);
        await listener.StartAsync(CancellationToken.None);
        return captured;
    }

    private static Func<Message, CancellationToken, Task> CaptureHandler(IMessageReceiver receiver)
    {
        Func<Message, CancellationToken, Task>? captured = null;
        receiver.StartAsync(Arg.Any<Func<Message, CancellationToken, Task>>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                captured = callInfo.Arg<Func<Message, CancellationToken, Task>>();
                return Task.CompletedTask;
            });

        return (message, token) => captured!(message, token);
    }

    private Message CreateValidMessage()
    {
        return CreateMessage(CreateEnvelope());
    }

    private Message CreateMessage(EventEnvelope envelope)
    {
        return new Message(JsonSerializer.Serialize(envelope, _serializerOptions), new Dictionary<string, object>());
    }

    private static EventEnvelope CreateEnvelope()
    {
        return new EventEnvelope(
            new EventSource("ProjectionAggregate", Guid.NewGuid(), "Project"),
            new Subject(Guid.NewGuid(), "Projection"),
            AuthenticatedContext.Empty,
            ClientChannel.Empty,
            new ProjectionTestEvent(Guid.NewGuid()),
            1);
    }

    private sealed class AsyncOnlyDependency : IAsyncDisposable
    {
        public int DisposeAsyncCalls { get; private set; }

        public async ValueTask DisposeAsync()
        {
            await Task.Yield();
            DisposeAsyncCalls++;
        }
    }

    private sealed class AsyncDependencyProjector : IViewProjector<ProjectionViewA>
    {
        public AsyncDependencyProjector(AsyncOnlyDependency dependency)
        {
            _ = dependency;
        }

        public Task<ProjectionResult<ProjectionViewA>> ProjectAsync(EventEnvelope @event)
        {
            return Task.FromResult(new ProjectionResult<ProjectionViewA>(ProjectionOutcome.Success));
        }
    }

    private sealed class ScopedTrackingProjector : IViewProjector<ProjectionViewA>
    {
        public int ProjectCalls { get; private set; }

        public Task<ProjectionResult<ProjectionViewA>> ProjectAsync(EventEnvelope @event)
        {
            ProjectCalls++;
            return Task.FromResult(new ProjectionResult<ProjectionViewA>(ProjectionOutcome.Success));
        }
    }

    private sealed class ThrowingEventEnvelopeConverter : JsonConverter<EventEnvelope>
    {
        public const string MarkerMessage = "custom projection serialiser used";

        public override EventEnvelope? Read(ref Utf8JsonReader reader, Type typeToConvert,
            JsonSerializerOptions options)
        {
            throw new InvalidOperationException(MarkerMessage);
        }

        public override void Write(Utf8JsonWriter writer, EventEnvelope value, JsonSerializerOptions options)
        {
            throw new InvalidOperationException(MarkerMessage);
        }
    }

    private sealed class TestEndpoint : ProjectionListenerEndpoint
    {
        public TestEndpoint(IMessageReceiver receiver, string subscription, Type viewType)
            : base(receiver, subscription, viewType)
        {
        }

        public override Task<ProjectionInvocationResult> ProjectAsync(IServiceProvider serviceProvider,
            EventEnvelope envelope)
        {
            throw new NotSupportedException();
        }
    }
}
