using Testcontainers.ServiceBus;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests.Environment;

public sealed class ServiceBusContainerFixture : IAsyncLifetime
{
    private readonly ServiceBusContainer _serviceBusContainer;

    public ServiceBusContainerFixture()
    {
        _serviceBusContainer = new ServiceBusBuilder("mcr.microsoft.com/azure-messaging/servicebus-emulator:latest")
            .WithAcceptLicenseAgreement(true)
            .WithConfig(GetServiceBusConfigPath())
            .Build();
    }

    public string ServiceBusConnectionString { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _serviceBusContainer.StartAsync();
        ServiceBusConnectionString = _serviceBusContainer.GetConnectionString();
    }

    public async Task DisposeAsync()
    {
        await _serviceBusContainer.DisposeAsync();
    }

    private static string GetServiceBusConfigPath()
    {
        return Path.Combine(AppContext.BaseDirectory, "FunctionalTests", "Environment", "service-bus-config.json");
    }
}
