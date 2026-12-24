using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using CascadeEsdm.Storage.CosmosDb;
using FluentAssertions;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Storage;

public class CosmosStorageEdgeTests
{
    private const string ConnectionString =
        "AccountEndpoint=https://localhost:8081/;AccountKey=C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMsEcaGQy67XIw/Jw==";

    [Fact]
    public void CosmosQueryStorage_WhenClientIsNull_ThrowsArgumentNullException()
    {
        var act = () => new CosmosQueryStorage<CoverageView>(null!, CreateOptions(), [new CoverageViewContainer()],
            NullLogger<CosmosQueryStorage<CoverageView>>.Instance);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void CosmosQueryStorage_WhenOptionsAreNull_ThrowsArgumentNullException()
    {
        var act = () => new CosmosQueryStorage<CoverageView>(CreateClient(), null!, [new CoverageViewContainer()],
            NullLogger<CosmosQueryStorage<CoverageView>>.Instance);

        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void CosmosQueryStorage_WhenContainerDefinitionCountIsNotOne_ThrowsInvalidOperationException(int count)
    {
        var definitions = Enumerable.Range(0, count).Select(_ => new CoverageViewContainer()).ToArray();

        var act = () => new CosmosQueryStorage<CoverageView>(CreateClient(), CreateOptions(), definitions,
            NullLogger<CosmosQueryStorage<CoverageView>>.Instance);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Cosmos query storage requires exactly one view container definition.");
    }

    [Fact]
    public async Task GetIndexedPageAsync_WhenCalled_ThrowsBecauseCosmosDoesNotSupportIndexedPaging()
    {
        var storage = CreateQueryStorage();
        var query = new CompiledQuery(typeof(CoverageView), nameof(CoverageView.Id), null,
            [new QuerySortField(nameof(CoverageView.Id), QuerySortDirection.Ascending, typeof(Guid))]);

        var act = () => storage.GetIndexedPageAsync(query, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10));

        await act.Should().ThrowAsync<QueryCapabilityException>()
            .WithMessage("Cosmos query storage does not support indexed paging.");
    }

    [Fact]
    public void CosmosViewProjectionPersistence_WhenClientIsNull_ThrowsArgumentNullException()
    {
        var act = () => new CosmosViewProjectionPersistence<CoverageView>(null!, CreateOptions(), [new CoverageViewContainer()],
            NullLogger<CosmosViewProjectionPersistence<CoverageView>>.Instance);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void CosmosViewProjectionPersistence_WhenOptionsAreNull_ThrowsArgumentNullException()
    {
        var act = () => new CosmosViewProjectionPersistence<CoverageView>(CreateClient(), null!, [new CoverageViewContainer()],
            NullLogger<CosmosViewProjectionPersistence<CoverageView>>.Instance);

        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void CosmosViewProjectionPersistence_WhenContainerDefinitionCountIsNotOne_ThrowsInvalidOperationException(int count)
    {
        var definitions = Enumerable.Range(0, count).Select(_ => new CoverageViewContainer()).ToArray();

        var act = () => new CosmosViewProjectionPersistence<CoverageView>(CreateClient(), CreateOptions(), definitions,
            NullLogger<CosmosViewProjectionPersistence<CoverageView>>.Instance);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Cosmos projection persistence requires exactly one view container definition.");
    }

    [Fact]
    public async Task SaveRowsAsync_WhenRowsAreEmpty_CompletesWithoutTouchingCosmos()
    {
        var persistence = CreatePersistence();
        var context = new ProjectionWriteContext(typeof(CoverageView), nameof(CoverageView), new ViewScope("scope"), "subject");

        var act = () => persistence.SaveRowsAsync([], context);

        await act.Should().NotThrowAsync();
    }

    [Fact]
    public async Task CosmosEventStreamFeed_WhenHandlerIsNull_ThrowsArgumentNullException()
    {
        var feed = new CosmosEventStreamFeed<CoverageDocument>(CreateClient(), new CosmosOptions { DatabaseName = "database" },
            new CoverageEventStreamContainer(), NullLogger<CosmosEventStreamFeed<CoverageDocument>>.Instance);

        var act = () => feed.StartAsync(null!, CancellationToken.None);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public void CosmosJsonNetSerializer_WhenRequestedTypeIsStream_ReturnsTheSameStream()
    {
        var serializer = new CosmosJsonNetSerializer();
        var stream = new MemoryStream([1, 2, 3]);

        var result = serializer.FromStream<MemoryStream>(stream);

        result.Should().BeSameAs(stream);
    }

    private static CosmosQueryStorage<CoverageView> CreateQueryStorage()
    {
        return new CosmosQueryStorage<CoverageView>(CreateClient(), CreateOptions(), [new CoverageViewContainer()],
            NullLogger<CosmosQueryStorage<CoverageView>>.Instance);
    }

    private static CosmosViewProjectionPersistence<CoverageView> CreatePersistence()
    {
        return new CosmosViewProjectionPersistence<CoverageView>(CreateClient(), CreateOptions(), [new CoverageViewContainer()],
            NullLogger<CosmosViewProjectionPersistence<CoverageView>>.Instance);
    }

    private static CosmosClient CreateClient()
    {
        return new CosmosClient(ConnectionString);
    }

    private static IOptions<CosmosOptions> CreateOptions()
    {
        return Options.Create(new CosmosOptions { DatabaseName = "database" });
    }

    private sealed class CoverageViewContainer : IViewContainerDefinition
    {
        public string Name => "views";
        public int TimeToLive => -1;
    }

    private sealed class CoverageEventStreamContainer : IEventStreamContainer
    {
        public string Name => "events";
        public int TimeToLive => -1;
    }

    private sealed class CoverageDocument : IDocument
    {
        public Guid Id { get; set; }
        public string PartitionKey { get; set; } = string.Empty;
    }

    private sealed class CoverageView : IView
    {
        public Guid Id { get; set; }
        public DateTimeOffset Created { get; set; }
        public DateTimeOffset Modified { get; set; }
        public IList<string> ClientPermissions { get; set; } = [];
        public Guid? ParentId { get; set; }
    }
}
