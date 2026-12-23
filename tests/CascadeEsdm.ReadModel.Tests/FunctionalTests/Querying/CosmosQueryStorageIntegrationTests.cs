using System.Net;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.Tests.FunctionalTests.Environment;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using CascadeEsdm.Storage.CosmosDb;
using FluentAssertions;
using Microsoft.Azure.Cosmos;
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

    [Fact]
    public async Task Cosmos_WhenSingleItemDoesNotExist_ReturnsOrdinaryMiss()
    {
        var storage = await CreateStorageAsync();

        var result = await storage.GetSingleAsync(CreateSingleQuery(), Guid.NewGuid(), ProviderConformanceScope.Value);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Cosmos_WhenViewContainerDoesNotExist_DoesNotConvertInfrastructureFailureToMiss()
    {
        var storage = new CosmosQueryStorage<ProviderConformanceView>(
            _fixture.Client,
            Options.Create(new CosmosOptions { DatabaseName = CosmosContainerFixture.DatabaseName }),
            [new MissingViewContainer()],
            NullLogger<CosmosQueryStorage<ProviderConformanceView>>.Instance);

        var act = () => storage.GetSingleAsync(CreateSingleQuery(), Guid.NewGuid(), ProviderConformanceScope.Value);

        var failure = await act.Should().ThrowAsync<CosmosException>();
        failure.Which.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static CompiledQuery CreateSingleQuery()
    {
        return new CompiledQuery(typeof(ProviderConformanceView), nameof(ProviderConformanceView.Id), null,
            [new QuerySortField(nameof(ProviderConformanceView.Id), QuerySortDirection.Ascending, typeof(Guid))]);
    }

    private sealed class MissingViewContainer : IViewContainerDefinition
    {
        public string Name => "missing-views";
        public int TimeToLive => -1;
    }
}
