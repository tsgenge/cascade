using Azure.Messaging.ServiceBus;
using CascadeEsdm.Messaging.AzureServiceBus;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Composition;

public class ServiceBusReceiverFactoryTests
{
    private const string ConnectionString =
        "Endpoint=sb://localhost:5672/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true";

    [Fact]
    public void Constructor_WhenClientNull_ThrowsArgumentNullException()
    {
        var act = () => new AzureServiceBusReceiverFactory(null!, false, null, null);

        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void CreateReceiver_WhenTopicInvalid_ThrowsArgumentException(string? topic)
    {
        var factory = CreateFactory();

        var act = () => factory.CreateReceiver(topic!, "subscription");

        act.Should().Throw<ArgumentException>().WithMessage("*Topic*");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void CreateReceiver_WhenSubscriptionInvalid_ThrowsArgumentException(string? subscription)
    {
        var factory = CreateFactory();

        var act = () => factory.CreateReceiver("topic", subscription!);

        act.Should().Throw<ArgumentException>().WithMessage("*Subscription*");
    }

    [Fact]
    public void CreateReceiver_WhenSessionsDisabled_CreatesNonSessionReceiver()
    {
        var factory = CreateFactory(requiresSessions: false);

        var receiver = factory.CreateReceiver("topic", "subscription");

        receiver.Should().BeOfType<AzureServiceBusReceiver>();
    }

    [Fact]
    public void CreateReceiver_WhenSessionsDisabled_PassesMaxAutoLockRenewalDurationToProcessor()
    {
        var maxAutoLockRenewalDuration = TimeSpan.FromMinutes(7);
        var factory = new AzureServiceBusReceiverFactory(new ServiceBusClient(ConnectionString), false, null,
            maxAutoLockRenewalDuration);

        var receiver = factory.CreateReceiver("topic", "subscription");

        var processor = typeof(AzureServiceBusReceiver)
            .GetField("_processor", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(receiver)
            .Should().BeOfType<ServiceBusProcessor>().Subject;
        processor.MaxAutoLockRenewalDuration.Should().Be(maxAutoLockRenewalDuration);
    }

    [Fact]
    public void CreateReceiver_WhenSessionsDisabledAndMaxAutoLockRenewalDurationOmitted_UsesDefault()
    {
        var factory = new AzureServiceBusReceiverFactory(new ServiceBusClient(ConnectionString), false, null, null);

        var receiver = factory.CreateReceiver("topic", "subscription");

        var processor = typeof(AzureServiceBusReceiver)
            .GetField("_processor", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(receiver)
            .Should().BeOfType<ServiceBusProcessor>().Subject;
        processor.MaxAutoLockRenewalDuration.Should().Be(TimeSpan.FromMinutes(5));
    }

    [Fact]
    public void CreateReceiver_WhenSessionsEnabled_PassesMaxAutoLockRenewalDurationToProcessor()
    {
        var maxAutoLockRenewalDuration = TimeSpan.FromMinutes(7);
        var factory = new AzureServiceBusReceiverFactory(new ServiceBusClient(ConnectionString), true, null,
            maxAutoLockRenewalDuration);

        var receiver = factory.CreateReceiver("topic", "subscription");

        var processor = typeof(AzureServiceBusSessionReceiver)
            .GetField("_sessionProcessor", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(receiver)
            .Should().BeOfType<ServiceBusSessionProcessor>().Subject;
        processor.MaxAutoLockRenewalDuration.Should().Be(maxAutoLockRenewalDuration);
    }

    [Fact]
    public void CreateReceiver_WhenSessionsEnabled_CreatesSessionReceiver()
    {
        var factory = CreateFactory(requiresSessions: true);

        var receiver = factory.CreateReceiver("topic", "subscription");

        receiver.Should().BeOfType<AzureServiceBusSessionReceiver>();
    }

    [Fact]
    public void CreateReceiver_WhenSessionOptionsOmitted_UsesDefaultsAndCreatesSessionReceiver()
    {
        var factory = new AzureServiceBusReceiverFactory(new ServiceBusClient(ConnectionString), true, null, null);

        var receiver = factory.CreateReceiver("topic", "subscription");

        receiver.Should().BeOfType<AzureServiceBusSessionReceiver>();
    }

    [Fact]
    public async Task DisposeAsync_DisposesClient()
    {
        var factory = CreateFactory();

        var act = async () => await factory.DisposeAsync();

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public void ServiceBusReceiverFactoryBuilder_WhenInfrastructureBuilderNull_ThrowsArgumentNullException()
    {
        var act = () => new ServiceBusReceiverFactoryBuilder(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ServiceBusReceiverFactoryBuilder_WhenConnectionStringNull_ThrowsArgumentNullException()
    {
        ServiceBusReceiverFactoryBuilder? captured = null;
        var services = new ServiceCollection();
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra.UsingAzureServiceBusReceiverFactory(builder =>
            {
                captured = builder;
                builder.WithConnectionString(ConnectionString);
            })));

        var act = () => captured!.WithConnectionString(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void UsingAzureServiceBusReceiverFactory_WhenConnectionStringMissing_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra.UsingAzureServiceBusReceiverFactory(_ => { })));

        act.Should().Throw<InvalidOperationException>().WithMessage("*WithConnectionString*");
    }

    [Fact]
    public void UsingAzureServiceBusReceiverFactory_WhenValid_RegistersMessageReceiverFactory()
    {
        var services = new ServiceCollection();

        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra.UsingAzureServiceBusReceiverFactory(factory => factory
                .WithConnectionString(ConnectionString)
                .WithSessions()
                .WithSessionIdleTimeout(TimeSpan.FromMinutes(1))
                .WithMaxAutoLockRenewalDuration(TimeSpan.FromMinutes(2)))));

        services.Should().Contain(s => s.ServiceType == typeof(IMessageReceiverFactory));
    }

    [Fact]
    public async Task UsingAzureServiceBusReceiverFactory_WhenResolved_CreatesMessageReceiverFactory()
    {
        var services = new ServiceCollection();
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra.UsingAzureServiceBusReceiverFactory(factory => factory
                .WithConnectionString(ConnectionString))));
        await using var provider = services.BuildServiceProvider();

        var factory = provider.GetRequiredService<IMessageReceiverFactory>();

        factory.Should().BeOfType<AzureServiceBusReceiverFactory>();
    }

    [Fact]
    public async Task UsingAzureServiceBusReceiverFactory_WhenNamedAndResolved_CreatesKeyedMessageReceiverFactory()
    {
        var services = new ServiceCollection();
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra.UsingAzureServiceBusReceiverFactory("projection", factory => factory
                .WithConnectionString(ConnectionString))));
        await using var provider = services.BuildServiceProvider();

        var factory = provider.GetRequiredKeyedService<IMessageReceiverFactory>("projection");

        factory.Should().BeOfType<AzureServiceBusReceiverFactory>();
    }

    [Fact]
    public void UsingAzureServiceBusReceiverFactory_WhenNamed_RegistersKeyedMessageReceiverFactory()
    {
        var services = new ServiceCollection();

        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra.UsingAzureServiceBusReceiverFactory("projection", factory => factory
                .WithConnectionString(ConnectionString))));

        services.Should().Contain(s => s.ServiceType == typeof(IMessageReceiverFactory) &&
                                      s.IsKeyedService && Equals(s.ServiceKey, "projection"));
        services.Should().NotContain(s => s.ServiceType == typeof(IMessageReceiverFactory) && !s.IsKeyedService);
    }

    [Fact]
    public void UsingAzureServiceBusReceiverFactory_WhenMultipleNamesUsed_RegistersEachKeyedFactory()
    {
        var services = new ServiceCollection();

        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingAzureServiceBusReceiverFactory("first", factory => factory
                    .WithConnectionString(ConnectionString))
                .UsingAzureServiceBusReceiverFactory("second", factory => factory
                    .WithConnectionString(ConnectionString))));

        services.Count(s => s.ServiceType == typeof(IMessageReceiverFactory) && s.IsKeyedService).Should().Be(2);
        services.Should().Contain(s => Equals(s.ServiceKey, "first"));
        services.Should().Contain(s => Equals(s.ServiceKey, "second"));
    }

    [Fact]
    public void ServiceBusReceiverFactoryBuilder_FluentMethods_ReturnBuilder()
    {
        var services = new ServiceCollection();
        ServiceBusReceiverFactoryBuilder? captured = null;
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra.UsingAzureServiceBusReceiverFactory(builder =>
            {
                captured = builder;
                builder.WithConnectionString(ConnectionString);
            })));

        captured.Should().NotBeNull();
        captured!.WithConnectionString(ConnectionString).Should().BeSameAs(captured);
        captured.WithSessions().Should().BeSameAs(captured);
        captured.WithSessionIdleTimeout(TimeSpan.FromMinutes(1)).Should().BeSameAs(captured);
        captured.WithMaxAutoLockRenewalDuration(TimeSpan.FromMinutes(2)).Should().BeSameAs(captured);
    }

    private static AzureServiceBusReceiverFactory CreateFactory(bool requiresSessions = false)
    {
        return new AzureServiceBusReceiverFactory(new ServiceBusClient(ConnectionString), requiresSessions,
            TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2));
    }
}
