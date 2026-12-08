namespace CascadeEsdm.SharedKernel.Infrastructure.Messaging;

public interface IMessageSender
{
    Task SendAsync(string queueOrTopic, Message message, MessageOptions? options = null,
        CancellationToken cancellationToken = default);

    Task SendBatchAsync(string queueOrTopic, IEnumerable<Message> messages,
        Func<Message, MessageOptions?>? optionsResolver = null, CancellationToken cancellationToken = default);
}
