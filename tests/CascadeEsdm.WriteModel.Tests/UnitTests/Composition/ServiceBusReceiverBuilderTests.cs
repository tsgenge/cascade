using Azure.Messaging.ServiceBus;
using CascadeEsdm.Messaging.AzureServiceBus;
using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.Composition;

public class ServiceBusReceiverBuilderTests
{
    [Fact]
    public void ServiceBusReceiverBuilder_WhenConnectionStringMissing_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        var infraBuilder = new InfrastructureBuilder(services);

        var act = () => infraBuilder.UsingAzureServiceBusReceiver(b =>
        {
            b.WithTopic("my-topic");
            b.WithSubscription("my-subscription");
        });

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Connection string*");
    }

    [Fact]
    public void ServiceBusReceiverBuilder_WhenTopicMissing_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        var infraBuilder = new InfrastructureBuilder(services);

        var act = () => infraBuilder.UsingAzureServiceBusReceiver(b =>
        {
            b.WithConnectionString("Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=key;SharedAccessKey=value");
            b.WithSubscription("my-subscription");
        });

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Topic*");
    }

    [Fact]
    public void ServiceBusReceiverBuilder_WhenSubscriptionMissing_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        var infraBuilder = new InfrastructureBuilder(services);

        var act = () => infraBuilder.UsingAzureServiceBusReceiver(b =>
        {
            b.WithConnectionString("Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=key;SharedAccessKey=value");
            b.WithTopic("my-topic");
        });

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Subscription*");
    }

    [Fact]
    public void ServiceBusReceiverBuilder_WhenAllSet_RegistersAzureServiceBusReceiverAsIMessageReceiver()
    {
        var services = new ServiceCollection();
        var infraBuilder = new InfrastructureBuilder(services);

        infraBuilder.UsingAzureServiceBusReceiver(b =>
        {
            b.WithConnectionString("Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=key;SharedAccessKey=value");
            b.WithTopic("my-topic");
            b.WithSubscription("my-subscription");
        });

        services.Should().Contain(s =>
            s.ServiceType == typeof(IMessageReceiver) &&
            !s.IsKeyedService);
    }

    [Fact]
    public void UsingAzureServiceBusReceiver_WhenNamedOverloadUsed_RegistersKeyedReceiverWithMatchingKey()
    {
        var services = new ServiceCollection();
        var infraBuilder = new InfrastructureBuilder(services);

        infraBuilder.UsingAzureServiceBusReceiver("orders", b =>
        {
            b.WithConnectionString("Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=key;SharedAccessKey=value");
            b.WithTopic("orders-topic");
            b.WithSubscription("policy-handler");
        });

        services.Should().Contain(s =>
            s.ServiceType == typeof(IMessageReceiver) &&
            s.IsKeyedService &&
            Equals(s.ServiceKey, "orders"));
    }

    [Fact]
    public async Task ServiceBusReceiverBuilder_WhenSessionReceiversResolved_UsesConfiguredSessionOptions()
    {
        var services = new ServiceCollection();
        var infraBuilder = new InfrastructureBuilder(services);
        const string connectionString = "Endpoint=sb://localhost:5672/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true";

        infraBuilder.UsingAzureServiceBusReceiver(b =>
        {
            b.WithConnectionString(connectionString);
            b.WithTopic("default-topic");
            b.WithSubscription("default-subscription");
            b.WithSessions();
            b.WithSessionIdleTimeout(TimeSpan.FromSeconds(30));
            b.WithMaxAutoLockRenewalDuration(TimeSpan.FromMinutes(7));
        });
        infraBuilder.UsingAzureServiceBusReceiver("orders", b =>
        {
            b.WithConnectionString(connectionString);
            b.WithTopic("orders-topic");
            b.WithSubscription("orders-subscription");
            b.WithSessions();
        });

        await using var provider = services.BuildServiceProvider();
        var defaultProcessor = provider.GetRequiredKeyedService<ServiceBusSessionProcessor>(nameof(ServiceBusReceiverBuilder));
        var namedProcessor = provider.GetRequiredKeyedService<ServiceBusSessionProcessor>("orders");
        var defaultReceiver = provider.GetRequiredService<IMessageReceiver>();
        var namedReceiver = provider.GetRequiredKeyedService<IMessageReceiver>("orders");

        defaultProcessor.SessionIdleTimeout.Should().Be(TimeSpan.FromSeconds(30));
        defaultProcessor.MaxAutoLockRenewalDuration.Should().Be(TimeSpan.FromMinutes(7));
        namedProcessor.SessionIdleTimeout.Should().Be(TimeSpan.MaxValue);
        namedProcessor.MaxAutoLockRenewalDuration.Should().Be(TimeSpan.FromMinutes(5));
        defaultReceiver.Should().NotBeNull();
        namedReceiver.Should().NotBeNull();
    }

}
