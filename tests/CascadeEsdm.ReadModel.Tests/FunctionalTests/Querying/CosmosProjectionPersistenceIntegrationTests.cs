using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Tests.FunctionalTests.Environment;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.Storage.CosmosDb;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests.Querying;

[Collection("Cosmos emulator")]
public class CosmosProjectionPersistenceIntegrationTests
{
    private readonly CosmosContainerFixture _fixture;

    public CosmosProjectionPersistenceIntegrationTests(CosmosContainerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task SaveRows_WhenSubjectsDiffer_AccumulatesSourcesAndUpdatesPayload()
    {
        var persistence = CreatePersistence();
        var scope = NewScope();
        var row = CreateRow();
        var firstSubject = $"subject-{Guid.NewGuid():n}";
        var secondSubject = $"subject-{Guid.NewGuid():n}";

        await persistence.SaveRowsAsync([row], CreateContext(scope, firstSubject));
        row.Name = "updated";
        await persistence.SaveRowsAsync([row], CreateContext(scope, secondSubject));

        var first = await persistence.GetRowsAsync(CreateQuery(scope, new ProjectionSourceSelection(firstSubject)));
        var second = await persistence.GetRowsAsync(CreateQuery(scope, new ProjectionSourceSelection(secondSubject)));
        first.Should().ContainSingle().Which.Name.Should().Be("updated");
        second.Should().ContainSingle().Which.Id.Should().Be(row.Id);
    }

    [Fact]
    public async Task GetRows_WhenPropertyEqualitySelected_ReturnsOnlyMatchingScopeAndRow()
    {
        var persistence = CreatePersistence();
        var scope = NewScope();
        var otherScope = NewScope();
        var row = CreateRow();
        var otherRow = CreateRow();
        otherRow.Id = row.Id;
        otherRow.Key = row.Key;

        await persistence.SaveRowsAsync([row], CreateContext(scope, $"subject-{Guid.NewGuid():n}"));
        await persistence.SaveRowsAsync([otherRow], CreateContext(otherScope, $"subject-{Guid.NewGuid():n}"));

        var rows = await persistence.GetRowsAsync(CreateQuery(scope,
            new ProjectionPropertySelection(nameof(CosmosProjectionPersistenceView.Key), row.Key, ProjectionRowOperation.Equal)));

        rows.Should().ContainSingle().Which.Id.Should().Be(row.Id);
    }

    [Fact]
    public async Task GetRows_WhenArrayContainmentSelected_MatchesTypedGuidValues()
    {
        var persistence = CreatePersistence();
        var scope = NewScope();
        var row = CreateRow();

        await persistence.SaveRowsAsync([row], CreateContext(scope, $"subject-{Guid.NewGuid():n}"));

        var hit = await persistence.GetRowsAsync(CreateQuery(scope,
            new ProjectionPropertySelection(nameof(CosmosProjectionPersistenceView.Keys), row.Key, ProjectionRowOperation.ArrayContains)));
        var miss = await persistence.GetRowsAsync(CreateQuery(scope,
            new ProjectionPropertySelection(nameof(CosmosProjectionPersistenceView.Keys), Guid.NewGuid(), ProjectionRowOperation.ArrayContains)));

        hit.Should().ContainSingle().Which.Id.Should().Be(row.Id);
        miss.Should().BeEmpty();
    }

    [Fact]
    public async Task GetRows_WhenStringContainmentSelected_UsesCaseInsensitiveLegacySemantics()
    {
        var persistence = CreatePersistence();
        var scope = NewScope();
        var row = CreateRow();
        row.Text = $"prefix-{row.Key.ToString().ToUpperInvariant()}-suffix";

        await persistence.SaveRowsAsync([row], CreateContext(scope, $"subject-{Guid.NewGuid():n}"));

        var rows = await persistence.GetRowsAsync(CreateQuery(scope,
            new ProjectionPropertySelection(nameof(CosmosProjectionPersistenceView.Text), row.Key, ProjectionRowOperation.StringContains)));

        rows.Should().ContainSingle().Which.Id.Should().Be(row.Id);
    }

    [Fact]
    public async Task SaveRows_WhenRowExists_PreservesCreatedMetadata()
    {
        var persistence = CreatePersistence();
        var scope = NewScope();
        var row = CreateRow();
        var firstSubject = $"subject-{Guid.NewGuid():n}";
        var secondSubject = $"subject-{Guid.NewGuid():n}";

        await persistence.SaveRowsAsync([row], CreateContext(scope, firstSubject));
        var container = _fixture.Client.GetContainer(CosmosContainerFixture.DatabaseName, ConformanceViewContainer.ContainerName);
        var before = await container.ReadItemAsync<CosmosViewDocument<CosmosProjectionPersistenceView>>(
            row.Id.ToString(), new Microsoft.Azure.Cosmos.PartitionKey(scope.Value));
        row.Name = "updated";
        await persistence.SaveRowsAsync([row], CreateContext(scope, secondSubject));
        var after = await container.ReadItemAsync<CosmosViewDocument<CosmosProjectionPersistenceView>>(
            row.Id.ToString(), new Microsoft.Azure.Cosmos.PartitionKey(scope.Value));

        after.Resource.Created.Should().Be(before.Resource.Created);
        after.Resource.Sources.Should().Equal(firstSubject, secondSubject);
    }

    [Fact]
    public async Task DeleteRows_WhenSelectionMatches_RemovesRowsAndReturnsDeletedPayload()
    {
        var persistence = CreatePersistence();
        var scope = NewScope();
        var row = CreateRow();

        await persistence.SaveRowsAsync([row], CreateContext(scope, $"subject-{Guid.NewGuid():n}"));
        var deleted = await persistence.DeleteRowsAsync(CreateQuery(scope,
            new ProjectionPropertySelection(nameof(CosmosProjectionPersistenceView.Key), row.Key, ProjectionRowOperation.Equal)));
        var afterDelete = await persistence.GetRowsAsync(CreateQuery(scope,
            new ProjectionPropertySelection(nameof(CosmosProjectionPersistenceView.Key), row.Key, ProjectionRowOperation.Equal)));

        deleted.Should().ContainSingle().Which.Id.Should().Be(row.Id);
        afterDelete.Should().BeEmpty();
    }

    private CosmosViewProjectionPersistence<CosmosProjectionPersistenceView> CreatePersistence()
    {
        return new CosmosViewProjectionPersistence<CosmosProjectionPersistenceView>(
            _fixture.Client,
            Options.Create(new CosmosOptions { DatabaseName = CosmosContainerFixture.DatabaseName }),
            [new ConformanceViewContainer()],
            NullLogger<CosmosViewProjectionPersistence<CosmosProjectionPersistenceView>>.Instance);
    }

    private static ProjectionWriteContext CreateContext(ViewScope scope, string subject)
    {
        return new ProjectionWriteContext(typeof(CosmosProjectionPersistenceView), nameof(CosmosProjectionPersistenceView), scope, subject);
    }

    private static ProjectionRowQuery CreateQuery(ViewScope scope, ProjectionRowSelection selection)
    {
        return new ProjectionRowQuery(typeof(CosmosProjectionPersistenceView), nameof(CosmosProjectionPersistenceView), scope, selection);
    }

    private static CosmosProjectionPersistenceView CreateRow()
    {
        var key = Guid.NewGuid();
        return new CosmosProjectionPersistenceView
        {
            Id = Guid.NewGuid(),
            Key = key,
            Keys = [key],
            Name = "initial",
            Text = key.ToString()
        };
    }

    private static ViewScope NewScope()
    {
        return new ViewScope($"projection-persistence-{Guid.NewGuid():n}");
    }

    public class CosmosProjectionPersistenceView : IView
    {
        public Guid Id { get; set; }
        public Guid? ParentId { get; set; }
        public DateTimeOffset Created { get; set; }
        public DateTimeOffset Modified { get; set; }
        public IList<string> ClientPermissions { get; set; } = new List<string>();
        public Guid Key { get; set; }
        public Guid[] Keys { get; set; } = [];
        public string Name { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
    }
}
