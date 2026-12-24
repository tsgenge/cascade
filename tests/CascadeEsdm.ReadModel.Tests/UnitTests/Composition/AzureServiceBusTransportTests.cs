using Azure.Messaging.ServiceBus;
using CascadeEsdm.Messaging.AzureServiceBus;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using FluentAssertions;
using NSubstitute;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Composition;

public class AzureServiceBusTransportTests
{
    private const string ConnectionString =
        "Endpoint=sb://localhost:5672/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true";

    [Fact]
    public async Task SendAsync_WhenMessageIsNull_ThrowsArgumentNullException()
    {
        var sender = CreateSender();

        var act = () => sender.SendAsync("topic", null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task SendAsync_WhenDestinationIsWhitespace_ThrowsArgumentException()
    {
        var sender = CreateSender();

        var act = () => sender.SendAsync(" ", new Message("body", new Dictionary<string, object>()));

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*Queue or topic name*");
    }

    [Fact]
    public async Task SendBatchAsync_WhenMessagesAreNull_ThrowsArgumentNullException()
    {
        var sender = CreateSender();

        var act = () => sender.SendBatchAsync("topic", null!);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task SendBatchAsync_WhenDestinationIsWhitespace_ThrowsArgumentException()
    {
        var sender = CreateSender();

        var act = () => sender.SendBatchAsync(" ", []);

        await act.Should().ThrowAsync<ArgumentException>()
            .WithMessage("*Queue or topic name*");
    }

    [Fact]
    public async Task SendBatchAsync_WhenBatchIsEmpty_CompletesWithoutCreatingASender()
    {
        var sender = CreateSender();

        var act = () => sender.SendBatchAsync("topic", []);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ApplyActionAsync_WhenNonSessionReceiverGetsForeignMessage_ThrowsInvalidOperationException()
    {
        var client = new ServiceBusClient(ConnectionString);
        var receiver = new AzureServiceBusReceiver(client.CreateProcessor("topic", "subscription"));

        var act = () => receiver.ApplyActionAsync(new Message("body", new Dictionary<string, object>()),
            MessageAction.Complete, null, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*was not created by {nameof(AzureServiceBusReceiver)}*");
    }

    [Fact]
    public async Task ApplyActionAsync_WhenSessionReceiverGetsForeignMessage_ThrowsInvalidOperationException()
    {
        var client = new ServiceBusClient(ConnectionString);
        var receiver = new AzureServiceBusSessionReceiver(client.CreateSessionProcessor("topic", "subscription"));

        var act = () => receiver.ApplyActionAsync(new Message("body", new Dictionary<string, object>()),
            MessageAction.Complete, null, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*was not created by {nameof(AzureServiceBusSessionReceiver)}*");
    }

    [Fact]
    public async Task ApplyActionAsync_WhenNonSessionReceiverSettles_DelegatesToEventArgs()
    {
        await using var client = new ServiceBusClient(ConnectionString);
        var receiver = new AzureServiceBusReceiver(client.CreateProcessor("topic", "subscription"));
        var cancellationToken = new CancellationTokenSource().Token;
        var (completeMessage, completeArgs) = CreateNonSessionMessage(client);
        var (abandonMessage, abandonArgs) = CreateNonSessionMessage(client);
        var (deadLetterMessage, deadLetterArgs) = CreateNonSessionMessage(client);
        completeArgs.CompleteMessageAsync(completeMessage.ReceivedMessage, cancellationToken)
            .Returns(Task.CompletedTask);
        abandonArgs.AbandonMessageAsync(abandonMessage.ReceivedMessage, null, cancellationToken)
            .Returns(Task.CompletedTask);
        deadLetterArgs.DeadLetterMessageAsync(deadLetterMessage.ReceivedMessage,
                "InvalidOperationException: failure", null, cancellationToken)
            .Returns(Task.CompletedTask);

        await receiver.ApplyActionAsync(completeMessage, MessageAction.Complete, null, cancellationToken);
        await receiver.ApplyActionAsync(abandonMessage, MessageAction.Abandon, null, cancellationToken);
        await receiver.ApplyActionAsync(deadLetterMessage, MessageAction.DeadLetter,
            new InvalidOperationException("failure"), cancellationToken);

        await completeArgs.Received(1).CompleteMessageAsync(completeMessage.ReceivedMessage, cancellationToken);
        await abandonArgs.Received(1).AbandonMessageAsync(abandonMessage.ReceivedMessage, null, cancellationToken);
        await deadLetterArgs.Received(1).DeadLetterMessageAsync(deadLetterMessage.ReceivedMessage,
            "InvalidOperationException: failure", null, cancellationToken);
    }

    [Fact]
    public async Task ApplyActionAsync_WhenNonSessionReceiverGetsUnsupportedAction_ThrowsArgumentOutOfRangeException()
    {
        await using var client = new ServiceBusClient(ConnectionString);
        var receiver = new AzureServiceBusReceiver(client.CreateProcessor("topic", "subscription"));
        var (message, _) = CreateNonSessionMessage(client);

        var act = () => receiver.ApplyActionAsync(message, (MessageAction)999, null, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    [Fact]
    public async Task ApplyActionAsync_WhenSessionReceiverSettles_DelegatesToEventArgs()
    {
        await using var client = new ServiceBusClient(ConnectionString);
        var receiver = new AzureServiceBusSessionReceiver(client.CreateSessionProcessor("topic", "subscription"));
        var cancellationToken = new CancellationTokenSource().Token;
        var (completeMessage, completeArgs) = CreateSessionMessage();
        var (abandonMessage, abandonArgs) = CreateSessionMessage();
        var (deadLetterMessage, deadLetterArgs) = CreateSessionMessage();
        completeArgs.CompleteMessageAsync(completeMessage.ReceivedMessage, cancellationToken)
            .Returns(Task.CompletedTask);
        abandonArgs.AbandonMessageAsync(abandonMessage.ReceivedMessage, null, cancellationToken)
            .Returns(Task.CompletedTask);
        deadLetterArgs.DeadLetterMessageAsync(deadLetterMessage.ReceivedMessage,
                "InvalidOperationException: failure", null, cancellationToken)
            .Returns(Task.CompletedTask);

        await receiver.ApplyActionAsync(completeMessage, MessageAction.Complete, null, cancellationToken);
        await receiver.ApplyActionAsync(abandonMessage, MessageAction.Abandon, null, cancellationToken);
        await receiver.ApplyActionAsync(deadLetterMessage, MessageAction.DeadLetter,
            new InvalidOperationException("failure"), cancellationToken);

        await completeArgs.Received(1).CompleteMessageAsync(completeMessage.ReceivedMessage, cancellationToken);
        await abandonArgs.Received(1).AbandonMessageAsync(abandonMessage.ReceivedMessage, null, cancellationToken);
        await deadLetterArgs.Received(1).DeadLetterMessageAsync(deadLetterMessage.ReceivedMessage,
            "InvalidOperationException: failure", null, cancellationToken);
    }

    [Fact]
    public async Task ApplyActionAsync_WhenSessionReceiverGetsUnsupportedAction_ThrowsArgumentOutOfRangeException()
    {
        await using var client = new ServiceBusClient(ConnectionString);
        var receiver = new AzureServiceBusSessionReceiver(client.CreateSessionProcessor("topic", "subscription"));
        var (message, _) = CreateSessionMessage();

        var act = () => receiver.ApplyActionAsync(message, (MessageAction)999, null, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    private static (AzureServiceBusMessage Message, ProcessMessageEventArgs EventArgs) CreateNonSessionMessage(
        ServiceBusClient client)
    {
        var receivedMessage = ServiceBusModelFactory.ServiceBusReceivedMessage(BinaryData.FromString("body"));
        var eventArgs = Substitute.For<ProcessMessageEventArgs>(receivedMessage, client.CreateReceiver("topic"),
            CancellationToken.None);
        return (new AzureServiceBusMessage("body", new Dictionary<string, object>(), receivedMessage, eventArgs),
            eventArgs);
    }

    private static (AzureServiceBusSessionMessage Message, ProcessSessionMessageEventArgs EventArgs)
        CreateSessionMessage()
    {
        var receivedMessage = ServiceBusModelFactory.ServiceBusReceivedMessage(BinaryData.FromString("body"));
        var eventArgs = Substitute.For<ProcessSessionMessageEventArgs>(receivedMessage,
            Substitute.For<ServiceBusSessionReceiver>(), CancellationToken.None);
        return (new AzureServiceBusSessionMessage("body", new Dictionary<string, object>(), receivedMessage,
            eventArgs), eventArgs);
    }

    private static AzureServiceBusSender CreateSender()
    {
        return new AzureServiceBusSender(new ServiceBusClient(ConnectionString));
    }
}
