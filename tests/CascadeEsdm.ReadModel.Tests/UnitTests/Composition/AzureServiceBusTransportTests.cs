using Azure.Messaging.ServiceBus;
using CascadeEsdm.Messaging.AzureServiceBus;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using FluentAssertions;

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

    private static AzureServiceBusSender CreateSender()
    {
        return new AzureServiceBusSender(new ServiceBusClient(ConnectionString));
    }
}
