using CascadeEsdm.WriteModel.Composition;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.WriteModel.Tests.FunctionalTests.Environment;

public class ServiceBusSenderEnvironment : IntegrationEnvironment
{
    protected override void ConfigureServices(IServiceCollection services, string azuriteConnectionString,
        string cosmosConnectionString, string serviceBusConnectionString)
    {
        services.AddCascadeEsdm(o =>
        {
            o.WithInfrastructure(i =>
            {
                i.UsingAzureServiceBusSender(s => s.WithConnectionString(serviceBusConnectionString))
                    .UsingAzureServiceBusSender("secondary", s => s.WithConnectionString(serviceBusConnectionString));
            });
        });
    }
}
