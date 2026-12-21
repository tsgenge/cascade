using Azure.Messaging.ServiceBus;
using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.Messaging.AzureServiceBus;

public class ServiceBusReceiverFactoryBuilder
{
    private readonly InfrastructureBuilder _infraBuilder;
    private readonly string? _name;
    private string? _connectionString;
    private TimeSpan? _maxAutoLockRenewalDuration;
    private bool _requiresSessions;
    private TimeSpan? _sessionIdleTimeout;

    internal ServiceBusReceiverFactoryBuilder(InfrastructureBuilder infraBuilder, string? name = null)
    {
        _infraBuilder = infraBuilder ?? throw new ArgumentNullException(nameof(infraBuilder));
        _name = name;
    }

    public ServiceBusReceiverFactoryBuilder WithConnectionString(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        return this;
    }

    public ServiceBusReceiverFactoryBuilder WithSessions(bool requiresSessions = true)
    {
        _requiresSessions = requiresSessions;
        return this;
    }

    public ServiceBusReceiverFactoryBuilder WithSessionIdleTimeout(TimeSpan timeout)
    {
        _sessionIdleTimeout = timeout;
        return this;
    }

    public ServiceBusReceiverFactoryBuilder WithMaxAutoLockRenewalDuration(TimeSpan duration)
    {
        _maxAutoLockRenewalDuration = duration;
        return this;
    }

    internal void Build()
    {
        if (string.IsNullOrEmpty(_connectionString))
            throw new InvalidOperationException("Connection string is required. Call WithConnectionString.");

        if (_name == null) {
            _infraBuilder.Services.AddSingleton<IMessageReceiverFactory>(_ => CreateFactory());
        }
        else {
            _infraBuilder.Services.AddKeyedSingleton<IMessageReceiverFactory>(_name, (_, _) => CreateFactory());
        }
    }

    private AzureServiceBusReceiverFactory CreateFactory()
    {
        return new AzureServiceBusReceiverFactory(new ServiceBusClient(_connectionString!), _requiresSessions,
            _sessionIdleTimeout, _maxAutoLockRenewalDuration);
    }
}
