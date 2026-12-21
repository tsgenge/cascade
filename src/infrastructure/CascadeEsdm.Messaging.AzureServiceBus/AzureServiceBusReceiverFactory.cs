using Azure.Messaging.ServiceBus;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;

namespace CascadeEsdm.Messaging.AzureServiceBus;

internal sealed class AzureServiceBusReceiverFactory : IMessageReceiverFactory, IAsyncDisposable
{
    private readonly ServiceBusClient _client;
    private readonly TimeSpan? _maxAutoLockRenewalDuration;
    private readonly bool _requiresSessions;
    private readonly TimeSpan? _sessionIdleTimeout;

    public AzureServiceBusReceiverFactory(ServiceBusClient client, bool requiresSessions,
        TimeSpan? sessionIdleTimeout, TimeSpan? maxAutoLockRenewalDuration)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _requiresSessions = requiresSessions;
        _sessionIdleTimeout = sessionIdleTimeout;
        _maxAutoLockRenewalDuration = maxAutoLockRenewalDuration;
    }

    public IMessageReceiver CreateReceiver(string topic, string subscription)
    {
        if (string.IsNullOrWhiteSpace(topic))
            throw new ArgumentException("Topic cannot be null or whitespace.", nameof(topic));

        if (string.IsNullOrWhiteSpace(subscription))
            throw new ArgumentException("Subscription cannot be null or whitespace.", nameof(subscription));

        if (_requiresSessions) {
            var sessionOptions = new ServiceBusSessionProcessorOptions
            {
                SessionIdleTimeout = _sessionIdleTimeout ?? TimeSpan.MaxValue,
                MaxAutoLockRenewalDuration = _maxAutoLockRenewalDuration ?? TimeSpan.FromMinutes(5)
            };
            return new AzureServiceBusSessionReceiver(_client.CreateSessionProcessor(topic, subscription, sessionOptions));
        }

        var processorOptions = new ServiceBusProcessorOptions
        {
            MaxAutoLockRenewalDuration = _maxAutoLockRenewalDuration ?? TimeSpan.FromMinutes(5)
        };
        return new AzureServiceBusReceiver(_client.CreateProcessor(topic, subscription, processorOptions));
    }

    public async ValueTask DisposeAsync()
    {
        await _client.DisposeAsync();
    }
}
