using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using FluentAssertions;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.Messaging;

public class MessageOptionsTests
{
    [Fact]
    public void Default_HasNullSessionId()
    {
        new MessageOptions().SessionId.Should().BeNull();
        MessageOptions.Empty.SessionId.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithSessionId_SetsSessionId()
    {
        var options = new MessageOptions(new SessionId("session-1"));

        options.SessionId.Should().NotBeNull();
        options.SessionId!.Value.Should().Be("session-1");
    }
}
