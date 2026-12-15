namespace CascadeEsdm.SharedKernel.Infrastructure.Messaging;

public interface IMessageReceiverFactory
{
    IMessageReceiver CreateReceiver(string topic, string subscription);
}
