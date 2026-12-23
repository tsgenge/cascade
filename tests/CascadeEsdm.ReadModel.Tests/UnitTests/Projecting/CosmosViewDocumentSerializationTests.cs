using System.Text.Json;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.Storage.CosmosDb;
using FluentAssertions;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Projecting;

public class CosmosViewDocumentSerializationTests
{
    [Fact]
    public void Serialize_WhenViewHasConcreteProperties_WritesThemWithoutTypeDiscriminator()
    {
        var document = CreateDocument();
        var serializer = new CosmosJsonNetSerializer();

        using var stream = serializer.ToStream(document);
        using var json = JsonDocument.Parse(stream);

        var root = json.RootElement;
        root.GetProperty("view").GetProperty("name").GetString().Should().Be("Golden");
        root.GetProperty("view").GetProperty("tags").EnumerateArray().Select(x => x.GetString())
            .Should().Equal("one", "two");
        root.GetProperty("view").TryGetProperty("$type", out _).Should().BeFalse();
        root.EnumerateObject().Select(x => x.Name).Should().Contain([
            "id", "partitionKey", "view", "type", "created", "sources", "groups", "_etag", "_ts"
        ]);
    }

    [Fact]
    public void SerializeThenDeserialize_WhenViewHasConcreteProperties_RoundTripsActualViewType()
    {
        var document = CreateDocument();
        var serializer = new CosmosJsonNetSerializer();

        using var stream = serializer.ToStream(document);
        var roundTripped = serializer.FromStream<CosmosViewDocument<GoldenSerializationView>>(stream);

        roundTripped.View.Should().BeOfType<GoldenSerializationView>();
        roundTripped.View!.Name.Should().Be(document.View!.Name);
        roundTripped.View.Tags.Should().Equal(document.View.Tags);
        roundTripped.PartitionKey.Should().Be(document.PartitionKey);
        roundTripped.Sources.Should().Equal(document.Sources);
    }

    [Fact]
    public void Deserialize_WhenLegacyViewOmitsConcreteProperties_ReadsDocumentWithDefaults()
    {
        const string legacyJson = """
{
  "id": "11111111-2222-3333-4444-555555555555",
  "partitionKey": "items-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa-goldenserializationview",
  "view": {
    "id": "11111111-2222-3333-4444-555555555555",
    "created": "2026-01-02T03:04:05+00:00",
    "modified": "2026-01-03T04:05:06+00:00",
    "clientPermissions": [],
    "parentId": "66666666-7777-8888-9999-000000000000"
  },
  "type": "GoldenSerializationView",
  "created": "2026-01-04T05:06:07+00:00",
  "sources": ["GoldenAggregate/11111111-2222-3333-4444-555555555555"],
  "groups": ["99999999-8888-7777-6666-555555555555"],
  "_etag": "*",
  "_ts": null
}
""";
        var serializer = new CosmosJsonNetSerializer();
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(legacyJson));

        var document = serializer.FromStream<CosmosViewDocument<GoldenSerializationView>>(stream);

        document.View.Should().NotBeNull();
        document.View!.Id.Should().Be(Guid.Parse("11111111-2222-3333-4444-555555555555"));
        document.View.Name.Should().BeEmpty();
        document.View.Tags.Should().BeEmpty();
    }

    private static CosmosViewDocument<GoldenSerializationView> CreateDocument()
    {
        return new CosmosViewDocument<GoldenSerializationView>
        {
            Id = Guid.Parse("11111111-2222-3333-4444-555555555555"),
            PartitionKey = "items-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa-goldenserializationview",
            Type = nameof(GoldenSerializationView),
            Created = new DateTimeOffset(2026, 1, 4, 5, 6, 7, TimeSpan.Zero),
            Sources = ["GoldenAggregate/11111111-2222-3333-4444-555555555555"],
            Groups = [Guid.Parse("99999999-8888-7777-6666-555555555555")],
            View = new GoldenSerializationView
            {
                Id = Guid.Parse("11111111-2222-3333-4444-555555555555"),
                ParentId = Guid.Parse("66666666-7777-8888-9999-000000000000"),
                Created = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
                Modified = new DateTimeOffset(2026, 1, 3, 4, 5, 6, TimeSpan.Zero),
                Name = "Golden",
                Tags = ["one", "two"]
            }
        };
    }

    public class GoldenSerializationView : IView
    {
        public Guid Id { get; set; }
        public Guid? ParentId { get; set; }
        public DateTimeOffset Created { get; set; }
        public DateTimeOffset Modified { get; set; }
        public IList<string> ClientPermissions { get; set; } = new List<string>();
        public string Name { get; set; } = string.Empty;
        public string[] Tags { get; set; } = [];
    }
}
