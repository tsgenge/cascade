using CascadeEsdm.Messaging.AzureServiceBus;
using CascadeEsdm.SharedKernel.Composition;

// ReSharper disable once CheckNamespace
namespace Microsoft.Extensions.DependencyInjection;

public static class ServiceBusReceiverFactoryInfrastructureBuilderExtensions
{
    public static InfrastructureBuilder UsingAzureServiceBusReceiverFactory(
        this InfrastructureBuilder builder,
        Action<ServiceBusReceiverFactoryBuilder> configure)
    {
        var receiverFactoryBuilder = new ServiceBusReceiverFactoryBuilder(builder);
        configure(receiverFactoryBuilder);
        receiverFactoryBuilder.Build();

        return builder;
    }
}
