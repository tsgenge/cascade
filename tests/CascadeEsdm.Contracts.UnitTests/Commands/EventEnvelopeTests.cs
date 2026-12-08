using CascadeEsdm.Contracts.Commands;
using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.Serialisation;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.TestDomain.People;
using FluentAssertions;
using System.Text.Json;

namespace CascadeEsdm.Contracts.UnitTests.Commands;

public class EventEnvelopeTests
{
    private static CommandEnvelope<TestCommand> NewEnvelope()
    {
        return new CommandEnvelope<TestCommand>(
            new TestCommand(Guid.NewGuid()),
            new AuthenticatedContext(new UserIdentity(Guid.NewGuid()), new Tenant(Guid.NewGuid())),
            ClientChannel.Empty);
    }

    [Fact]
    public void Constructor_SetsPropertiesFromArguments()
    {
        var source = new EventSource("TestAssembly/TestAggregate", Guid.NewGuid(), "TestCommand");
        var subject = new Subject(Guid.NewGuid(), "TestAggregate");
        var securityContext = AuthenticatedContext.Empty;
        var channel = ClientChannel.Empty;
        var @event = new TestDomainEvent();

        var envelope = new EventEnvelope(source, subject, securityContext, channel, @event, 7);

        envelope.Source.Should().Be(source);
        envelope.Subject.Should().Be(subject);
        envelope.SecurityContext.Should().Be(securityContext);
        envelope.Channel.Should().Be(channel);
        envelope.Event.Should().Be(@event);
        envelope.Sequence.Should().Be(7);
        envelope.Type.Should().Be(nameof(TestDomainEvent));
        envelope.Id.Should().NotBeEmpty();
        envelope.Time.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void JsonConstructor_SetsAllProperties()
    {
        var id = Guid.NewGuid();
        var source = new EventSource("TestAssembly/TestAggregate", Guid.NewGuid(), "TestCommand");
        var subject = new Subject(Guid.NewGuid(), "TestAggregate");
        var securityContext = AuthenticatedContext.Empty;
        var channel = ClientChannel.Empty;
        var @event = new TestDomainEvent();
        var time = DateTimeOffset.UtcNow.AddHours(-1);

        var envelope = new EventEnvelope(id, source, subject, securityContext, channel, @event, 3,
            "CustomType", time);

        envelope.Id.Should().Be(id);
        envelope.Type.Should().Be("CustomType");
        envelope.Time.Should().Be(time);
    }

    [Fact]
    public void CreateEvent_WithAggregate_IncrementsLastSequence()
    {
        var aggregate = new PersonAggregate { Id = Guid.NewGuid() };
        var envelope = NewEnvelope();

        var evt = envelope.CreateEvent(new TestDomainEvent(), aggregate);

        aggregate.LastSequence.Should().Be(1);
        evt.Sequence.Should().Be(1);
    }

    [Fact]
    public void CreateEvent_WithAggregate_SetsEnvelopeMetadata()
    {
        var aggregate = new PersonAggregate { Id = Guid.NewGuid() };
        var envelope = NewEnvelope();
        var @event = new TestDomainEvent();

        var evt = envelope.CreateEvent(@event, aggregate);

        evt.Event.Should().Be(@event);
        evt.SecurityContext.Should().Be(envelope.SecurityContext);
        evt.Channel.Should().Be(envelope.Channel);
        evt.Subject.Should().Be(envelope.Command.GetSubject(envelope));
        evt.Source.Command.Should().Be(envelope.Type);
        evt.Source.CommandId.Should().Be(envelope.Id);
    }

    [Fact]
    public void CreateEvent_WithNonAggregate_UsesZeroSequence()
    {
        var envelope = NewEnvelope();

        var evt = envelope.CreateEvent(new TestDomainEvent(), new NonAggregate());

        evt.Sequence.Should().Be(0);
    }

    [Fact]
    public void CreateEvent_WithoutAggregate_UsesProvidedSequence()
    {
        var envelope = NewEnvelope();

        var evt = envelope.CreateEvent<TestCommand>(new TestDomainEvent(), 42);

        evt.Sequence.Should().Be(42);
    }

    [Fact]
    public void JsonRoundTrip_PreservesEnvelope()
    {
        var envelope = NewEnvelope();
        var original = envelope.CreateEvent(new TestDomainEvent(), new PersonAggregate { Id = Guid.NewGuid() });

        var json = JsonSerializer.Serialize(original, DefaultSerialisationSettings.UsingTypeQualifiedName());
        var deserialised = JsonSerializer.Deserialize<EventEnvelope>(json,
            DefaultSerialisationSettings.UsingTypeQualifiedName());

        deserialised.Should().NotBeNull();
        deserialised!.Id.Should().Be(original.Id);
        deserialised.Type.Should().Be(original.Type);
        deserialised.Sequence.Should().Be(original.Sequence);
        deserialised.Subject.Should().Be(original.Subject);
        deserialised.Source.Should().Be(original.Source);
        deserialised.Channel.Should().Be(original.Channel);
        deserialised.Event.Should().BeOfType<TestDomainEvent>();
    }

    private record TestDomainEvent : IDomainEvent;

    private class NonAggregate;
}
