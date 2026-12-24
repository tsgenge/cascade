using CascadeEsdm.ReadModel.Infrastructure;
using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SignalR;
using FluentAssertions;
using Microsoft.Azure.SignalR.Management;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Composition;

public class SignalRBuilderTests
{
    private const string ConnectionString =
        "Endpoint=https://localhost:5001;AccessKey=AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=;Version=1.0;";

    [Fact]
    public void Constructor_WhenInfrastructureBuilderNull_ThrowsArgumentNullException()
    {
        var act = () => new SignalRBuilder(null!);

        act.Should().Throw<ArgumentNullException>()
            .Which.ParamName.Should().Be("infrastructure");
    }

    [Fact]
    public void UsingSignalRNotifications_WhenConnectionStringMissing_ThrowsValidationException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingSignalRNotifications(signalR => signalR
                    .WithHubName("views"))));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*connection string*WithConnectionString*");
    }

    [Fact]
    public void UsingSignalRNotifications_WhenHubNameMissing_ThrowsValidationException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingSignalRNotifications(signalR => signalR
                    .WithConnectionString(ConnectionString))));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*hub name*WithHubName*");
    }

    [Fact]
    public void UsingSignalRNotifications_WhenValid_RegistersNotifierAndAzureSignalRServices()
    {
        var services = new ServiceCollection();

        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingSignalRNotifications(signalR => signalR
                    .WithConnectionString(ConnectionString)
                    .WithHubName("views"))));

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IViewNotificationService) &&
            d.ImplementationType == typeof(SignalRViewNotifier) &&
            d.Lifetime == ServiceLifetime.Scoped);
        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(ServiceManager) &&
            d.ImplementationFactory != null &&
            d.Lifetime == ServiceLifetime.Singleton);
        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(ServiceHubContext) &&
            d.ImplementationFactory != null &&
            d.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void UsingSignalRNotifications_WhenValid_CanResolveServiceManagerWithoutConnecting()
    {
        var services = new ServiceCollection();
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingSignalRNotifications(signalR => signalR
                    .WithConnectionString(ConnectionString)
                    .WithHubName("views"))));
        using var provider = services.BuildServiceProvider();

        var manager = provider.GetService<ServiceManager>();

        manager.Should().NotBeNull();
    }

    [Fact]
    public void UsingSignalRNotifications_WhenValid_CanResolveHubContextWithoutConnecting()
    {
        var services = new ServiceCollection();
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingSignalRNotifications(signalR => signalR
                    .WithConnectionString(ConnectionString)
                    .WithHubName("views"))));
        using var provider = services.BuildServiceProvider();

        var context = provider.GetService<ServiceHubContext>();

        context.Should().NotBeNull();
    }

    [Fact]
    public void SignalRConfig_CanStoreConnectionString()
    {
        var config = new SignalRConfig { SignalRConnection = ConnectionString };

        config.SignalRConnection.Should().Be(ConnectionString);
    }
}
