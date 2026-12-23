using CascadeEsdm.WriteModel.Abstractions.Domain.ValueObjects;
using CascadeEsdm.WriteModel.CommandHandling;
using CascadeEsdm.WriteModel.Tests.UnitTests.CommandHandling;
using FluentAssertions;
using System.Net.Http;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.CommandHandling;

public class CommandResponseAndActionTests
{
    [Fact]
    public void CommandResponse_WithExplicitSubject_PreservesCommandMetadataEventsAndEmptyActions()
    {
        var envelope = TestTools.CreateCommandEnvelope();
        var subject = envelope.Command.GetSubject(envelope);
        var events = new[] { TestTools.CreateEventEnvelope(commandEnvelope: envelope) };

        var response = new CommandResponse(envelope, subject, events);

        response.CommandId.Should().Be(envelope.Id);
        response.CommandType.Should().Be(envelope.Type);
        response.Subject.Should().Be(subject);
        response.Events.Should().BeSameAs(events);
        response.Actions.Should().BeEmpty();
    }

    [Fact]
    public void CommandResponse_WithoutExplicitSubject_DerivesSubjectFromCommand()
    {
        var envelope = TestTools.CreateCommandEnvelope();
        var events = new[] { TestTools.CreateEventEnvelope(commandEnvelope: envelope) };

        var response = new CommandResponse(envelope, events);

        response.Subject.Should().Be(envelope.Command.GetSubject(envelope));
        response.Events.Should().BeSameAs(events);
    }

    [Fact]
    public void CommandResponse_WithActions_PreservesActions()
    {
        var envelope = TestTools.CreateCommandEnvelope();
        var subject = envelope.Command.GetSubject(envelope);
        var events = new[] { TestTools.CreateEventEnvelope(commandEnvelope: envelope) };
        var actions = new[] { new AvailableAction("get", "/people/1", HttpMethod.Get) };

        var response = new CommandResponse(envelope, subject, events, actions);

        response.Actions.Should().BeSameAs(actions);
    }

    [Fact]
    public void AvailableAction_PreservesNameUriAndMethod()
    {
        var action = new AvailableAction("cancel", "/orders/1/cancel", HttpMethod.Post);

        action.Name.Should().Be("cancel");
        action.Uri.Should().Be("/orders/1/cancel");
        action.Method.Should().Be(HttpMethod.Post);
    }
}
