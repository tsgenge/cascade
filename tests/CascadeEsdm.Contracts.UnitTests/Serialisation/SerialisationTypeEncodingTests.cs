using CascadeEsdm.OtherTestDomain.Domain.Monsters;
using CascadeEsdm.OtherTestDomain.Domain.Monsters.Commands;
using CascadeEsdm.OtherTestDomain.Domain.Monsters.Events;
using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Serialisation;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;
using FluentAssertions;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CascadeEsdm.Contracts.UnitTests.Serialisation;

public class SerialisationTypeEncodingTests
{
    [Fact]
    public void Serialised_And_Schema_Namespaces_Match()
    {
        var envelope = new EventEnvelope(
            EventSource.ForAggregate<MonsterAggregate>(Guid.NewGuid(), nameof(EatPerson)),
            new Subject(Guid.NewGuid(), "Monster"),
            AuthenticatedContext.Empty,
            ClientChannel.Empty,
            new OtherTestDomain.Domain.Monsters.Events.PersonEaten(Guid.NewGuid(), 10),
            0
            );

        var payload = JsonSerializer.Serialize(envelope, DefaultSerialisationSettings.ForMessageBus());
        var json = JsonNode.Parse(payload);
        var expectedType = typeof(OtherTestDomain.Schema.Domain.Monsters.Events.PersonEaten);
        var eventType = json?["event"]?["$type"]?.GetValue<string>();
        var assemblyQualifiedName = expectedType.AssemblyQualifiedName!;
        var expectedName = assemblyQualifiedName.Substring(0, assemblyQualifiedName.IndexOf("Version=") - 2);
        eventType.Should().Be(expectedName);
    }
}