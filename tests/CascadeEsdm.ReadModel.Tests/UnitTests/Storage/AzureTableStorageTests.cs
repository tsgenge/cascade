using System.Text.Json;
using Azure;
using Azure.Data.Tables;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using CascadeEsdm.Storage.Azure;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NSubstitute;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Storage;

public class AzureTableStorageTests
{
    [Fact]
    public void AzureTableStore_WhenEntityTableClientIsNull_ThrowsArgumentNullException()
    {
        var act = () => new AzureTableStore<CoverageTableEntity>(null!,
            new CapturingLogger<AzureTableStore<CoverageTableEntity>>());

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public async Task GetAsync_WhenPayloadIsValid_DeserializesEntityAndRestoresTableMetadata()
    {
        var tableClient = Substitute.For<TableClient>();
        var store = CreateStore(tableClient);
        var storedEntity = new CoverageTableEntity
        {
            PartitionKey = "wrong-partition",
            RowKey = "wrong-row",
            ETag = "wrong-etag",
            Value = "stored"
        };
        var embedded = new EmbeddedEntity
        {
            PartitionKey = "partition",
            RowKey = "row",
            Payload = JsonSerializer.Serialize(storedEntity),
            ETag = new ETag("table-etag")
        };
        tableClient.GetEntityIfExistsAsync<EmbeddedEntity>(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(Response.FromValue(embedded, Substitute.For<Response>()));

        var result = await store.GetAsync("partition", "row");

        result.Should().NotBeNull();
        result!.Value.Should().Be("stored");
        result.PartitionKey.Should().Be("partition");
        result.RowKey.Should().Be("row");
        result.ETag.Should().Be("table-etag");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task GetAsync_WhenPayloadIsEmpty_ReturnsNull(string? payload)
    {
        var tableClient = Substitute.For<TableClient>();
        var store = CreateStore(tableClient);
        var embedded = new EmbeddedEntity
        {
            PartitionKey = "partition",
            RowKey = "row",
            Payload = payload
        };
        tableClient.GetEntityIfExistsAsync<EmbeddedEntity>(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(Response.FromValue(embedded, Substitute.For<Response>()));

        var result = await store.GetAsync("partition", "row");

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAsync_WhenPayloadCannotBeDeserialised_LogsAndReturnsNull()
    {
        var tableClient = Substitute.For<TableClient>();
        var logger = new CapturingLogger<AzureTableStore<CoverageTableEntity>>();
        var store = new AzureTableStore<CoverageTableEntity>(new TestEntityTableClient(tableClient), logger);
        var embedded = new EmbeddedEntity
        {
            PartitionKey = "partition",
            RowKey = "row",
            Payload = "not-json"
        };
        tableClient.GetEntityIfExistsAsync<EmbeddedEntity>(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<IEnumerable<string>>(), Arg.Any<CancellationToken>())
            .Returns(Response.FromValue(embedded, Substitute.For<Response>()));

        var result = await store.GetAsync("partition", "row");

        result.Should().BeNull();
        logger.Entries.Should().ContainSingle().Which.Level.Should().Be(LogLevel.Error);
    }

    [Fact]
    public async Task UpsertAsync_SerializesEntityIntoAnEmbeddedTableRow()
    {
        var tableClient = Substitute.For<TableClient>();
        var store = CreateStore(tableClient);
        var entity = new CoverageTableEntity
        {
            PartitionKey = "partition",
            RowKey = "row",
            ETag = "etag",
            Value = "stored"
        };

        await store.UpsertAsync(entity);

        await tableClient.Received(1).UpsertEntityAsync(
            Arg.Is<EmbeddedEntity>(embedded =>
                embedded.PartitionKey == "partition" &&
                embedded.RowKey == "row" &&
                embedded.ETag == new ETag("etag") &&
                embedded.Payload != null &&
                embedded.Payload.Contains("stored")),
            Arg.Any<TableUpdateMode>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void EntityTableClient_WhenTableNameAttributeExists_UsesAttributedTableName()
    {
        var serviceClient = new TableServiceClient("UseDevelopmentStorage=true");

        var client = new EntityTableClient<AttributedTableEntity>(serviceClient);

        client.GetTableClient().Name.Should().Be("customcoverage");
    }

    [Fact]
    public void EntityTableClient_WhenTableNameAttributeIsAbsent_UsesLowercaseTypeName()
    {
        var serviceClient = new TableServiceClient("UseDevelopmentStorage=true");

        var client = new EntityTableClient<CoverageTableEntity>(serviceClient);

        client.GetTableClient().Name.Should().Be("coveragetableentity");
    }

    [Fact]
    public void EmbeddedEntity_StoresAzureTableMetadataAndPayload()
    {
        var timestamp = DateTimeOffset.UtcNow;
        var entity = new EmbeddedEntity
        {
            PartitionKey = "partition",
            RowKey = "row",
            Type = "type",
            Payload = "payload",
            Timestamp = timestamp,
            ETag = new ETag("etag")
        };

        entity.PartitionKey.Should().Be("partition");
        entity.RowKey.Should().Be("row");
        entity.Type.Should().Be("type");
        entity.Payload.Should().Be("payload");
        entity.Timestamp.Should().Be(timestamp);
        entity.ETag.Should().Be(new ETag("etag"));
    }

    [Fact]
    public void UsingAzureTableStorage_WhenConnectionStringMissing_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infrastructure => infrastructure.UsingAzureTableStorage(_ => { })));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Azure Table Storage connection string is required*");
    }

    [Fact]
    public void UsingAzureTableStorage_WhenConfigured_RegistersTableStorageServices()
    {
        var services = new ServiceCollection();

        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infrastructure => infrastructure.UsingAzureTableStorage(builder =>
                builder.WithConnectionString("UseDevelopmentStorage=true"))));

        services.Should().Contain(descriptor => descriptor.ServiceType == typeof(TableServiceClient));
        services.Should().Contain(descriptor => descriptor.ServiceType == typeof(IEntityTableClient<>));
        services.Should().Contain(descriptor => descriptor.ServiceType == typeof(ITableStore<>));
    }

    private static AzureTableStore<CoverageTableEntity> CreateStore(TableClient tableClient)
    {
        return new AzureTableStore<CoverageTableEntity>(new TestEntityTableClient(tableClient),
            new CapturingLogger<AzureTableStore<CoverageTableEntity>>());
    }

    private sealed class TestEntityTableClient(TableClient tableClient) : IEntityTableClient<CoverageTableEntity>
    {
        public TableClient GetTableClient()
        {
            return tableClient;
        }
    }

    private class CoverageTableEntity : CascadeEsdm.SharedKernel.Infrastructure.Storage.ITableEntity
    {
        public string PartitionKey { get; set; } = string.Empty;
        public string RowKey { get; set; } = string.Empty;
        public DateTimeOffset? Timestamp { get; set; }
        public string ETag { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }

    [TableName(Name = "customcoverage")]
    private sealed class AttributedTableEntity : CoverageTableEntity;

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, Exception? Exception, string Message)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            return NullScope.Instance;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, exception, formatter(state, exception)));
        }
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();
        public void Dispose() { }
    }
}
