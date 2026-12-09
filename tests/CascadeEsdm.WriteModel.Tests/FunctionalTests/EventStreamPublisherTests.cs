using Azure.Messaging.ServiceBus;
using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.Serialisation;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.OtherTestDomain.Domain.Monsters.Events;
using CascadeEsdm.Storage.CosmosDb;
using CascadeEsdm.WriteModel.EventStream;
using CascadeEsdm.WriteModel.Tests.FunctionalTests.Environment;
using FluentAssertions;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using Xunit.Abstractions;
using SchemaPersonEaten = CascadeEsdm.OtherTestDomain.Schema.Domain.Monsters.Events.PersonEaten;

namespace CascadeEsdm.WriteModel.Tests.FunctionalTests;

[Collection("Integration")]
public class EventStreamPublisherTests : IntegrationTestBase<EventStreamPublisherEnvironment>
{
    private const string TopicName = "event-stream";
    private const string SubscriptionName = "event-stream-test";

    private readonly SharedContainerFixture _containers;

    public EventStreamPublisherTests(ITestOutputHelper output, EventStreamPublisherEnvironment environment,
        SharedContainerFixture containers)
        : base(output, environment, containers)
    {
        _containers = containers;
    }

    [Fact]
    public async Task EventStreamPublisher_Publishes_Cosmos_Document_To_ServiceBus_Topic()
    {
        var personId = Guid.NewGuid();
        var subject = new Subject(Guid.NewGuid(), "Monster");
        var envelope = new EventEnvelope(
            new EventSource("MonsterAggregate", Guid.NewGuid(), "EatPerson"),
            subject,
            AuthenticatedContext.Empty,
            ClientChannel.Empty,
            new PersonEaten(personId, 500),
            0);

        var partitionKey = $"publisher-test-{Guid.NewGuid():N}";
        var document = new EventDocument(envelope.Id, partitionKey, envelope);

        var clientOptions = SharedContainerFixture.CreateEmulatorClientOptions();
        clientOptions.Serializer = new CosmosJsonNetSerializer();
        using var cosmosClient = new CosmosClient(_containers.CosmosConnectionString, clientOptions);
        var container = cosmosClient.GetDatabase("cascade").GetContainer(new EventStreamContainer().Name);
        await container.CreateItemAsync(document, new PartitionKey(partitionKey));

        await using var serviceBusClient = new ServiceBusClient(_containers.ServiceBusConnectionString);
        var received = await ReceiveForSubjectAsync(serviceBusClient, subject.Value, personId);

        received.Should().NotBeNull("the event stream publisher should publish the inserted document");
        received!.SessionId.Should().Be(subject.Value);

        var published = JsonSerializer.Deserialize<EventEnvelope>(received.Body.ToString(),
            DefaultSerialisationSettings.ForMessageBus());
        published.Should().NotBeNull();
        published!.Event.Should().BeOfType<SchemaPersonEaten>();
        ((SchemaPersonEaten)published.Event).PersonId.Should().Be(personId);
    }

    private static async Task<ServiceBusReceivedMessage?> ReceiveForSubjectAsync(
        ServiceBusClient client, string sessionId, Guid personId)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(120);

        while (DateTime.UtcNow < deadline)
        {
            ServiceBusSessionReceiver? sessionReceiver = null;
            try
            {
                sessionReceiver = await client.AcceptSessionAsync(TopicName, SubscriptionName, sessionId,
                    cancellationToken: CancellationToken.None);
            }
            catch (ServiceBusException)
            {
                await Task.Delay(1000, CancellationToken.None);
                continue;
            }

            await using (sessionReceiver)
            {
                var messages = await sessionReceiver.ReceiveMessagesAsync(10, TimeSpan.FromSeconds(10));
                foreach (var message in messages)
                {
                    var matches = message.Body.ToString().Contains(personId.ToString());
                    if (matches)
                    {
                        await sessionReceiver.CompleteMessageAsync(message);
                        return message;
                    }

                    await sessionReceiver.AbandonMessageAsync(message);
                }
            }
        }

        return null;
    }
}
