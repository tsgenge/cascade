using Azure.Messaging.ServiceBus;
using CascadeEsdm.Messaging.AzureServiceBus;
using CascadeEsdm.SharedKernel.Exceptions;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using CascadeEsdm.WriteModel.Tests.FunctionalTests.Environment;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace CascadeEsdm.WriteModel.Tests.FunctionalTests;

[Collection("Integration")]
public class ServiceBusSenderTests : IntegrationTestBase<ServiceBusSenderEnvironment>
{
    private const string TopicName = "sender-stream";
    private const string SubscriptionName = "sender-policies";
    private const string SessionTopicName = "sender-session-stream";
    private const string SessionSubscriptionName = "sender-session";

    private readonly SharedContainerFixture _containers;

    public ServiceBusSenderTests(ITestOutputHelper output, ServiceBusSenderEnvironment environment,
        SharedContainerFixture containers)
        : base(output, environment, containers)
    {
        _containers = containers;
    }

    [Fact]
    public void Sender_Resolves_From_Service_Provider()
    {
        var sender = Environment.ServiceProvider.GetRequiredService<IMessageSender>();
        var namedSender = Environment.ServiceProvider.GetRequiredKeyedService<IMessageSender>("secondary");

        sender.Should().NotBeNull();
        namedSender.Should().NotBeNull();
        namedSender.Should().NotBeSameAs(sender);
    }

    [Fact]
    public async Task SendAsync_Message_Can_Be_Received_With_Body_And_ApplicationProperties()
    {
        var sender = Environment.ServiceProvider.GetRequiredService<IMessageSender>();
        var properties = new Dictionary<string, object> { ["test-id"] = Guid.NewGuid().ToString() };
        var message = new Message("sender-body", properties);

        await using var client = new ServiceBusClient(_containers.ServiceBusConnectionString);
        await DrainSubscriptionAsync(client);

        await sender.SendAsync(TopicName, message, cancellationToken: CancellationToken.None);

        var received = await ReceiveMessagesAsync(client, TopicName, SubscriptionName, 1);
        received.Should().ContainSingle();
        received[0].Body.ToString().Should().Be("sender-body");
        received[0].ApplicationProperties["test-id"].Should().Be(properties["test-id"]);
    }

    [Fact]
    public async Task SendAsync_With_SessionId_Sets_SessionId_On_Received_Message()
    {
        var sender = Environment.ServiceProvider.GetRequiredService<IMessageSender>();
        var sessionId = $"session-{Guid.NewGuid():N}";

        await using var client = new ServiceBusClient(_containers.ServiceBusConnectionString);

        await sender.SendAsync(SessionTopicName, new Message("session-body", new Dictionary<string, object>()),
            new MessageOptions(new SessionId(sessionId)),
            cancellationToken: CancellationToken.None);

        await using var sessionReceiver = await AcceptSessionWithRetryAsync(client, sessionId);
        var received = await sessionReceiver.ReceiveMessagesAsync(1, TimeSpan.FromSeconds(10));

        received.Should().ContainSingle();
        received[0].SessionId.Should().Be(sessionId);
        received[0].Body.ToString().Should().Be("session-body");
    }

    [Fact]
    public async Task SendBatchAsync_Delivers_All_Messages()
    {
        var sender = Environment.ServiceProvider.GetRequiredService<IMessageSender>();
        var bodies = new[] { "batch-1", "batch-2", "batch-3" };
        var messages = bodies
            .Select(b => new Message(b, new Dictionary<string, object>()))
            .ToList();

        await using var client = new ServiceBusClient(_containers.ServiceBusConnectionString);
        await DrainSubscriptionAsync(client);

        await sender.SendBatchAsync(TopicName, messages, cancellationToken: CancellationToken.None);

        var received = await ReceiveMessagesAsync(client, TopicName, SubscriptionName, bodies.Length);
        received.Select(m => m.Body.ToString()).Should().BeEquivalentTo(bodies);
    }

    [Fact]
    public async Task SendBatchAsync_With_SessionResolver_Sets_SessionId_Per_Message()
    {
        var sender = Environment.ServiceProvider.GetRequiredService<IMessageSender>();
        var sessionA = $"batch-session-a-{Guid.NewGuid():N}";
        var sessionB = $"batch-session-b-{Guid.NewGuid():N}";
        var messages = new[]
        {
            new Message("a-1", new Dictionary<string, object> { ["session"] = sessionA }),
            new Message("a-2", new Dictionary<string, object> { ["session"] = sessionA }),
            new Message("b-1", new Dictionary<string, object> { ["session"] = sessionB }),
            new Message("b-2", new Dictionary<string, object> { ["session"] = sessionB })
        };

        Func<Message, MessageOptions?> resolver = m =>
            new MessageOptions(new SessionId((string)m.ApplicationProperties["session"]));

        await using var client = new ServiceBusClient(_containers.ServiceBusConnectionString);

        await sender.SendBatchAsync(SessionTopicName, messages, resolver,
            cancellationToken: CancellationToken.None);

        foreach (var (sessionId, expectedBodies) in new[]
                 {
                     (sessionA, new[] { "a-1", "a-2" }),
                     (sessionB, new[] { "b-1", "b-2" })
                 })
        {
            await using var sessionReceiver = await AcceptSessionWithRetryAsync(client, sessionId);
            var received = await sessionReceiver.ReceiveMessagesAsync(expectedBodies.Length,
                TimeSpan.FromSeconds(10));

            received.Should().HaveCount(expectedBodies.Length);
            received.Should().OnlyContain(m => m.SessionId == sessionId);
            received.Select(m => m.Body.ToString()).Should().BeEquivalentTo(expectedBodies);
        }
    }

    [Fact]
    public async Task SendBatchAsync_With_Mixed_Session_And_NonSession_Messages_Delivers_All()
    {
        var sender = Environment.ServiceProvider.GetRequiredService<IMessageSender>();
        var sessionId = $"mixed-session-{Guid.NewGuid():N}";
        var messages = new[]
        {
            new Message("mixed-1", new Dictionary<string, object> { ["session"] = sessionId }),
            new Message("mixed-2", new Dictionary<string, object>()),
            new Message("mixed-3", new Dictionary<string, object>())
        };

        Func<Message, MessageOptions?> resolver = m =>
            m.ApplicationProperties.TryGetValue("session", out var value)
                ? new MessageOptions(new SessionId((string)value))
                : null;

        await using var client = new ServiceBusClient(_containers.ServiceBusConnectionString);
        await DrainSubscriptionAsync(client);

        await sender.SendBatchAsync(TopicName, messages, resolver,
            cancellationToken: CancellationToken.None);

        var received = await ReceiveMessagesAsync(client, TopicName, SubscriptionName, messages.Length);
        received.Select(m => m.Body.ToString()).Should().BeEquivalentTo(messages.Select(m => m.Body));
    }

    [Fact]
    public async Task SendAsync_To_Missing_Entity_Throws_BusEntityMissingException()
    {
        var sender = Environment.ServiceProvider.GetRequiredService<IMessageSender>();

        var act = () => sender.SendAsync("missing-entity", new Message("body", new Dictionary<string, object>()),
            cancellationToken: CancellationToken.None);

        await act.Should().ThrowAsync<BusEntityMissingException>();
    }

    [Fact]
    public async Task SendBatchAsync_To_Missing_Entity_Throws_BusEntityMissingException()
    {
        var sender = Environment.ServiceProvider.GetRequiredService<IMessageSender>();
        var messages = new[] { new Message("body", new Dictionary<string, object>()) };

        var act = () => sender.SendBatchAsync("missing-entity", messages,
            cancellationToken: CancellationToken.None);

        await act.Should().ThrowAsync<BusEntityMissingException>();
    }

    private static async Task<List<ServiceBusReceivedMessage>> ReceiveMessagesAsync(
        ServiceBusClient client, string topic, string subscription, int expectedCount)
    {
        await using var receiver = client.CreateReceiver(topic, subscription);
        var received = await receiver.ReceiveMessagesAsync(expectedCount, TimeSpan.FromSeconds(15));

        foreach (var message in received)
            await receiver.CompleteMessageAsync(message);

        return received.ToList();
    }

    private static async Task DrainSubscriptionAsync(ServiceBusClient client)
    {
        await using var receiver = client.CreateReceiver(TopicName, SubscriptionName);

        while (await receiver.ReceiveMessageAsync(TimeSpan.FromSeconds(2)) is { } message)
            await receiver.CompleteMessageAsync(message);
    }

    private static async Task<ServiceBusSessionReceiver> AcceptSessionWithRetryAsync(
        ServiceBusClient client, string sessionId)
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(30);

        while (true)
        {
            try
            {
                return await client.AcceptSessionAsync(SessionTopicName, SessionSubscriptionName, sessionId,
                    cancellationToken: CancellationToken.None);
            }
            catch (ServiceBusException) when (DateTime.UtcNow < deadline)
            {
                await Task.Delay(500, CancellationToken.None);
            }
        }
    }
}
