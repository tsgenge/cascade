using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.Composition;

public class ServiceBusSenderBuilderTests
{
    [Fact]
    public void ServiceBusSenderBuilder_WhenConnectionStringMissing_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        var infraBuilder = new InfrastructureBuilder(services);

        var act = () => infraBuilder.UsingAzureServiceBusSender(b => { });

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Connection string*");
    }

    [Fact]
    public void ServiceBusSenderBuilder_WhenAllSet_RegistersAzureServiceBusSenderAsIMessageSender()
    {
        var services = new ServiceCollection();
        var infraBuilder = new InfrastructureBuilder(services);

        infraBuilder.UsingAzureServiceBusSender(b =>
        {
            b.WithConnectionString("Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=key;SharedAccessKey=value");
        });

        services.Should().Contain(s =>
            s.ServiceType == typeof(IMessageSender) &&
            !s.IsKeyedService);
    }

    [Fact]
    public void UsingAzureServiceBusSender_WhenNamedOverloadUsed_RegistersKeyedSenderWithMatchingKey()
    {
        var services = new ServiceCollection();
        var infraBuilder = new InfrastructureBuilder(services);

        infraBuilder.UsingAzureServiceBusSender("orders", b =>
        {
            b.WithConnectionString("Endpoint=sb://test.servicebus.windows.net/;SharedAccessKeyName=key;SharedAccessKey=value");
        });

        services.Should().Contain(s =>
            s.ServiceType == typeof(IMessageSender) &&
            s.IsKeyedService &&
            Equals(s.ServiceKey, "orders"));
    }
}
