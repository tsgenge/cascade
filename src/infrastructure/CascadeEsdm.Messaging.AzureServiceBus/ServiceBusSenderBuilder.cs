using Azure.Messaging.ServiceBus;
using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.Messaging.AzureServiceBus;

public class ServiceBusSenderBuilder
{
    private readonly InfrastructureBuilder _infraBuilder;
    private readonly string? _name;
    private string? _connectionString;
    private ServiceBusClientOptions? _clientOptions;

    internal ServiceBusSenderBuilder(InfrastructureBuilder infraBuilder, string? name = null)
    {
        _infraBuilder = infraBuilder ?? throw new ArgumentNullException(nameof(infraBuilder));
        _name = name ?? nameof(ServiceBusSenderBuilder);
    }

    public ServiceBusSenderBuilder WithConnectionString(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        return this;
    }

    public ServiceBusSenderBuilder WithClientOptions(ServiceBusClientOptions clientOptions)
    {
        _clientOptions = clientOptions ?? throw new ArgumentNullException(nameof(clientOptions));
        return this;
    }

    internal void Build()
    {
        if (string.IsNullOrEmpty(_connectionString))
            throw new InvalidOperationException("Connection string is required. Call WithConnectionString.");

        _infraBuilder.Services.AddKeyedSingleton<ServiceBusClient>(_name, (_, _) =>
        {
            return _clientOptions != null
                ? new ServiceBusClient(_connectionString, _clientOptions)
                : new ServiceBusClient(_connectionString);
        });

        if (_name == nameof(ServiceBusSenderBuilder))
        {
            _infraBuilder.Services.AddSingleton<IMessageSender>(sp =>
            {
                var client = sp.GetRequiredKeyedService<ServiceBusClient>(_name);
                return new AzureServiceBusSender(client);
            });
        }
        else
        {
            _infraBuilder.Services.AddKeyedSingleton<IMessageSender>(_name, (sp, _) =>
            {
                var client = sp.GetRequiredKeyedService<ServiceBusClient>(_name);
                return new AzureServiceBusSender(client);
            });
        }
    }
}
