using CascadeEsdm.Storage.CosmosDb;
using FluentAssertions;
using System.Text;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.Storage;

public class CosmosJsonNetSerializerTests
{
    [Fact]
    public void FromStream_WhenJsonNull_ReturnsNull()
    {
        var serializer = new CosmosJsonNetSerializer();
        var stream = new MemoryStream(Encoding.UTF8.GetBytes("null"));

        var result = serializer.FromStream<string?>(stream);

        result.Should().BeNull();
    }

    [Fact]
    public void FromStream_AfterToStream_RoundTripsString()
    {
        var serializer = new CosmosJsonNetSerializer();
        using var stream = serializer.ToStream("test-value");

        var result = serializer.FromStream<string>(stream);

        result.Should().Be("test-value");
    }
}
