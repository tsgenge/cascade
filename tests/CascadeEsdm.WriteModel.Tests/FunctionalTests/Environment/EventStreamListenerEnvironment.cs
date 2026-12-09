using CascadeEsdm.WriteModel.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.WriteModel.Tests.FunctionalTests.Environment;

public class EventStreamListenerEnvironment : IntegrationEnvironment
{
    protected override void ConfigureServices(IServiceCollection services, string azuriteConnectionString,
        string cosmosConnectionString, string serviceBusConnectionString)
    {
        services.AddCascadeEsdm(o =>
        {
            o.WithInfrastructure(i =>
                {
                    i.UsingCosmosDbStorage(cosmosConfig =>
                        {
                            cosmosConfig
                                .WithConnectionString(cosmosConnectionString)
                                .WithOptions(CreateEmulatorClientOptions())
                                .WithDatabaseName("cascade")
                                .WithEventStreamContainer<EventStreamContainer>();
                        })
                        .UsingAzureServiceBusSender(s => s.WithConnectionString(serviceBusConnectionString));
                })
                .WithWriteModel(b => b
                    .AddEventStreamListener(configure: l => l.WithTopic("event-stream")));
        });
    }
}
