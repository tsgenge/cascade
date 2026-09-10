namespace CascadeEsdm.SharedKernel.Infrastructure.Messaging;

public interface IMessageSender
{
    Task SendAsync(string queueOrTopic, Message message, CancellationToken cancellationToken);
    Task SendBatchAsync(string queueOrTopic, IEnumerable<Message> messages, CancellationToken cancellationToken);
}
