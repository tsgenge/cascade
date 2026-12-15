using Azure.Messaging.ServiceBus;
using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.Serialisation;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.OtherTestDomain.Schema.Domain.Monsters.Events;
using CascadeEsdm.ReadModel.Composition;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Tests.FunctionalTests.Environment;
using CascadeEsdm.ReadModel.Tests.UnitTests.Projecting;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using System.Text.Json;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests;

public class ProjectionListenerIntegrationTests : IClassFixture<ServiceBusContainerFixture>
{
    private const string TopicName = "projection-stream";

    private readonly ServiceBusContainerFixture _containers;

    public ProjectionListenerIntegrationTests(ServiceBusContainerFixture containers)
    {
        _containers = containers;
    }

    [Fact]
    public async Task ProjectionListener_WhenEventEnvelopePublished_InvokesEveryRegisteredViewProjector()
    {
        var firstReceived = new TaskCompletionSource<EventEnvelope>(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondReceived = new TaskCompletionSource<EventEnvelope>(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstProjector = Substitute.For<IViewProjector<ProjectionViewA>>();
        var secondProjector = Substitute.For<IViewProjector<ProjectionViewB>>();
        firstProjector.ProjectAsync(Arg.Any<EventEnvelope>())
            .Returns(call =>
            {
                firstReceived.TrySetResult(call.Arg<EventEnvelope>());
                return Task.FromResult(new ProjectionResult<ProjectionViewA>(ProjectionOutcome.Success));
            });
        secondProjector.ProjectAsync(Arg.Any<EventEnvelope>())
            .Returns(call =>
            {
                secondReceived.TrySetResult(call.Arg<EventEnvelope>());
                return Task.FromResult(new ProjectionResult<ProjectionViewB>(ProjectionOutcome.Success));
            });

        var services = new ServiceCollection();
        services.AddSingleton(firstProjector);
        services.AddSingleton(secondProjector);
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingAzureServiceBusReceiverFactory(factory => factory
                    .WithConnectionString(_containers.ServiceBusConnectionString)
                    .WithSessions()))
            .WithReadModel(read => read
                .AddProjectionListener(listener => listener
                    .WithTopic(TopicName)
                    .AddView<ProjectionViewA>()
                    .AddView<ProjectionViewB>())));

        await using var provider = services.BuildServiceProvider();
        var hostedService = provider.GetServices<IHostedService>().Should().ContainSingle().Subject;
        await hostedService.StartAsync(CancellationToken.None);

        var personId = Guid.NewGuid();
        var envelope = new EventEnvelope(
            new EventSource("MonsterAggregate", Guid.NewGuid(), "EatPerson"),
            new Subject(Guid.NewGuid(), "Monster"),
            AuthenticatedContext.Empty,
            ClientChannel.Empty,
            new PersonEaten(personId, 500),
            1);
        var payload = JsonSerializer.Serialize(envelope, DefaultSerialisationSettings.ForMessageBus());

        try {
            await using var client = new ServiceBusClient(_containers.ServiceBusConnectionString);
            var sender = client.CreateSender(TopicName);
            await sender.SendMessageAsync(new ServiceBusMessage(payload) { SessionId = envelope.Subject.Value });

            var bothReceived = Task.WhenAll(firstReceived.Task, secondReceived.Task);
            var completed = await Task.WhenAny(bothReceived, Task.Delay(TimeSpan.FromSeconds(60)));
            completed.Should().BeSameAs(bothReceived,
                "one event published to the topic should reach every per-view subscription");
        }
        finally {
            await hostedService.StopAsync(CancellationToken.None);
        }

        var firstEnvelope = await firstReceived.Task;
        var secondEnvelope = await secondReceived.Task;
        firstEnvelope.Id.Should().Be(envelope.Id);
        secondEnvelope.Id.Should().Be(envelope.Id);
        firstEnvelope.Event.Should().BeOfType<PersonEaten>()
            .Which.PersonId.Should().Be(personId);
        secondEnvelope.Event.Should().BeOfType<PersonEaten>()
            .Which.PersonId.Should().Be(personId);
    }
}
