using Azure.Messaging.ServiceBus;
using CascadeEsdm.SharedKernel.Exceptions;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;

namespace CascadeEsdm.Messaging.AzureServiceBus;

internal class AzureServiceBusSender : IMessageSender
{
    private readonly ServiceBusClient _client;

    public AzureServiceBusSender(ServiceBusClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    public async Task SendAsync(string queueOrTopic, Message message, MessageOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        if (message == null)
            throw new ArgumentNullException(nameof(message));
        if (string.IsNullOrWhiteSpace(queueOrTopic))
            throw new ArgumentException("Queue or topic name cannot be null or whitespace.", nameof(queueOrTopic));

        await using var sender = _client.CreateSender(queueOrTopic);

        try
        {
            var serviceBusMessage = CreateServiceBusMessage(message, options);
            await sender.SendMessageAsync(serviceBusMessage, cancellationToken);
        }
        catch (ServiceBusException ex) when (ex.Reason == ServiceBusFailureReason.MessagingEntityNotFound)
        {
            throw new BusEntityMissingException(queueOrTopic, ex);
        }
    }

    public async Task SendBatchAsync(string queueOrTopic, IEnumerable<Message> messages,
        Func<Message, MessageOptions?>? optionsResolver = null, CancellationToken cancellationToken = default)
    {
        if (messages == null)
            throw new ArgumentNullException(nameof(messages));
        if (string.IsNullOrWhiteSpace(queueOrTopic))
            throw new ArgumentException("Queue or topic name cannot be null or whitespace.", nameof(queueOrTopic));

        var messageList = messages.ToList();
        if (messageList.Count == 0)
            return;

        await using var sender = _client.CreateSender(queueOrTopic);

        try
        {
            var serviceBusMessages = messageList
                .Select(m => CreateServiceBusMessage(m, optionsResolver?.Invoke(m)))
                .ToList();
            
            var currentIndex = 0;
            while (currentIndex < serviceBusMessages.Count)
            {
                using var messageBatch = await sender.CreateMessageBatchAsync(cancellationToken);

                while (currentIndex < serviceBusMessages.Count)
                {
                    if (!messageBatch.TryAddMessage(serviceBusMessages[currentIndex]))
                    {
                        if (messageBatch.Count == 0)
                        {
                            throw new InvalidOperationException("Message is too large to fit in a batch.");
                        }
                        break;
                    }
                    currentIndex++;
                }

                if (messageBatch.Count > 0)
                {
                    await sender.SendMessagesAsync(messageBatch, cancellationToken);
                }
            }
        }
        catch (ServiceBusException ex) when (ex.Reason == ServiceBusFailureReason.MessagingEntityNotFound)
        {
            throw new BusEntityMissingException(queueOrTopic, ex);
        }
    }

    private static ServiceBusMessage CreateServiceBusMessage(Message message, MessageOptions? options)
    {
        var serviceBusMessage = new ServiceBusMessage(message.Body);

        if (options?.SessionId is { } sessionId)
            serviceBusMessage.SessionId = sessionId.Value;

        foreach (var property in message.ApplicationProperties)
        {
            serviceBusMessage.ApplicationProperties[property.Key] = property.Value;
        }

        return serviceBusMessage;
    }
}
