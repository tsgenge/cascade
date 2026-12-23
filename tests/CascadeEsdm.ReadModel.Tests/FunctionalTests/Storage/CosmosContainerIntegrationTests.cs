using System.Text.Json.Serialization;
using CascadeEsdm.ReadModel.Tests.FunctionalTests.Environment;
using CascadeEsdm.SharedKernel.Exceptions;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using CascadeEsdm.SharedKernel.Querying;
using CascadeEsdm.Storage.CosmosDb;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests.Storage;

[Collection("Cosmos emulator")]
public class CosmosContainerIntegrationTests
{
    private readonly CosmosContainerFixture _fixture;

    public CosmosContainerIntegrationTests(CosmosContainerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task CosmosContainer_CrudBatchAndPagedOperations_UseDocumentPartitionBehavior()
    {
        var container = CreateContainer();
        var partition = $"coverage-{Guid.NewGuid():N}";
        var document = new CoverageDocument
        {
            Id = Guid.NewGuid(),
            PartitionKey = partition,
            Value = "created"
        };

        await container.AddAsync(document);
        var created = await container.GetAsync<CoverageDocument>(document.Id, partition);
        created.Should().NotBeNull();
        created!.Value.Should().Be("created");

        var conflict = () => container.AddAsync(document);
        await conflict.Should().ThrowAsync<ConflictException>()
            .WithMessage("The entity already exists.");

        document.Value = "upserted";
        await container.UpsertAsync(document);
        var upserted = await container.GetAsync<CoverageDocument>(document.Id, partition);
        upserted!.Value.Should().Be("upserted");

        await container.UpsertBatchAsync<CoverageDocument>([]);
        var batchDocuments = Enumerable.Range(0, 2)
            .Select(index => new CoverageDocument
            {
                Id = Guid.NewGuid(),
                PartitionKey = partition,
                Value = $"batch-{index}"
            })
            .ToArray();
        await container.UpsertBatchAsync(batchDocuments);
        foreach (var batchDocument in batchDocuments) {
            var stored = await container.GetAsync<CoverageDocument>(batchDocument.Id, partition);
            stored!.Value.Should().Be(batchDocument.Value);
        }

        var page = await container.GetPageAsync<CoverageDocument>(new PartitionedPageQuery(
            new PageQuery("SELECT * FROM c WHERE c.id = @id", 10),
            partition,
            new Dictionary<string, string> { ["@id"] = batchDocuments[0].Id.ToString() }));
        page.Page.Should().ContainSingle(item => item.Id == batchDocuments[0].Id);

        var missing = await container.GetAsync<CoverageDocument>(Guid.NewGuid(), partition);
        missing.Should().BeNull();

        await container.DeleteAsync<CoverageDocument>(document.Id, partition);
        var deleted = await container.GetAsync<CoverageDocument>(document.Id, partition);
        deleted.Should().BeNull();
    }

    private CosmosDbContainer<CoverageContainerDefinition> CreateContainer()
    {
        return new CosmosDbContainer<CoverageContainerDefinition>(
            _fixture.Client,
            Options.Create(new CosmosOptions { DatabaseName = CosmosContainerFixture.DatabaseName }),
            NullLogger<CosmosDbContainer<CoverageContainerDefinition>>.Instance);
    }

    private sealed class CoverageContainerDefinition : IDocumentContainerDefinition
    {
        public string Name => ConformanceEventStreamContainer.ContainerName;
        public int TimeToLive => -1;
    }

    private sealed class CoverageDocument : IDocument
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }
        [JsonPropertyName("partitionKey")]
        public string PartitionKey { get; set; } = string.Empty;
        [JsonPropertyName("value")]
        public string Value { get; set; } = string.Empty;
    }
}
