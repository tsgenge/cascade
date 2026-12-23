using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Tests.FunctionalTests.Environment;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.Storage.SqlServer;
using FluentAssertions;
using Microsoft.Data.SqlClient;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests.Querying;

public class SqlServerProjectionPersistenceIntegrationTests : IClassFixture<SqlServer2025ContainerFixture>
{
    private readonly SqlServer2025ContainerFixture _fixture;

    public SqlServerProjectionPersistenceIntegrationTests(SqlServer2025ContainerFixture fixture)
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
            new ProjectionPropertySelection(nameof(SqlProjectionPersistenceView.Key), row.Key, ProjectionRowOperation.Equal)));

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
            new ProjectionPropertySelection(nameof(SqlProjectionPersistenceView.Keys), row.Key, ProjectionRowOperation.ArrayContains)));
        var miss = await persistence.GetRowsAsync(CreateQuery(scope,
            new ProjectionPropertySelection(nameof(SqlProjectionPersistenceView.Keys), Guid.NewGuid(), ProjectionRowOperation.ArrayContains)));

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
            new ProjectionPropertySelection(nameof(SqlProjectionPersistenceView.Text), row.Key, ProjectionRowOperation.StringContains)));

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
        var before = await ReadCreatedAsync(row.Id, scope);
        row.Name = "updated";
        await persistence.SaveRowsAsync([row], CreateContext(scope, secondSubject));
        var after = await ReadCreatedAsync(row.Id, scope);
        var rows = await persistence.GetRowsAsync(CreateQuery(scope, new ProjectionSourceSelection(firstSubject)));

        after.Should().Be(before);
        rows.Should().ContainSingle().Which.Name.Should().Be("updated");
    }

    [Fact]
    public async Task DeleteRows_WhenSelectionMatches_RemovesRowsAndReturnsDeletedPayload()
    {
        var persistence = CreatePersistence();
        var scope = NewScope();
        var row = CreateRow();

        await persistence.SaveRowsAsync([row], CreateContext(scope, $"subject-{Guid.NewGuid():n}"));
        var deleted = await persistence.DeleteRowsAsync(CreateQuery(scope,
            new ProjectionPropertySelection(nameof(SqlProjectionPersistenceView.Key), row.Key, ProjectionRowOperation.Equal)));
        var afterDelete = await persistence.GetRowsAsync(CreateQuery(scope,
            new ProjectionPropertySelection(nameof(SqlProjectionPersistenceView.Key), row.Key, ProjectionRowOperation.Equal)));

        deleted.Should().ContainSingle().Which.Id.Should().Be(row.Id);
        afterDelete.Should().BeEmpty();
    }

    private async Task<DateTimeOffset> ReadCreatedAsync(Guid rowKey, ViewScope scope)
    {
        await using var connection = new SqlConnection(_fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            "SELECT [Created] FROM [cascade_read].[ReadModels] WHERE [ModelType] = @modelType AND [Scope] = @scope AND [RowKey] = @rowKey",
            connection);
        command.Parameters.AddWithValue("@modelType", SqlServerModelNames.GetModelTypeName(typeof(SqlProjectionPersistenceView)));
        command.Parameters.AddWithValue("@scope", scope.Value);
        command.Parameters.AddWithValue("@rowKey", rowKey);
        return (DateTimeOffset)(await command.ExecuteScalarAsync())!;
    }

    private SqlServerViewProjectionPersistence<SqlProjectionPersistenceView> CreatePersistence()
    {
        return new SqlServerViewProjectionPersistence<SqlProjectionPersistenceView>(
            new SqlServerSchemaInitializer(new SqlServerOptions { ConnectionString = _fixture.ConnectionString }));
    }

    private static ProjectionWriteContext CreateContext(ViewScope scope, string subject)
    {
        return new ProjectionWriteContext(typeof(SqlProjectionPersistenceView), nameof(SqlProjectionPersistenceView), scope, subject);
    }

    private static ProjectionRowQuery CreateQuery(ViewScope scope, ProjectionRowSelection selection)
    {
        return new ProjectionRowQuery(typeof(SqlProjectionPersistenceView), nameof(SqlProjectionPersistenceView), scope, selection);
    }

    private static SqlProjectionPersistenceView CreateRow()
    {
        var key = Guid.NewGuid();
        return new SqlProjectionPersistenceView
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

    public class SqlProjectionPersistenceView : IView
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
