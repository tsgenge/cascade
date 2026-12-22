using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.Tests.FunctionalTests.Environment;
using CascadeEsdm.Storage.CosmosDb;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests.Querying;

[Collection("Cosmos emulator")]
public class CosmosQueryStorageIntegrationTests : ProviderQueryConformanceTests
{
    private readonly CosmosContainerFixture _fixture;

    public CosmosQueryStorageIntegrationTests(CosmosContainerFixture fixture)
    {
        _fixture = fixture;
    }

    protected override Task<IQueryStorage<ProviderConformanceView>> CreateStorageAsync()
    {
        return Task.FromResult<IQueryStorage<ProviderConformanceView>>(
            new CosmosQueryStorage<ProviderConformanceView>(
                _fixture.Client,
                Options.Create(new CosmosOptions { DatabaseName = CosmosContainerFixture.DatabaseName }),
                [new ConformanceViewContainer()],
                NullLogger<CosmosQueryStorage<ProviderConformanceView>>.Instance));
    }
}
