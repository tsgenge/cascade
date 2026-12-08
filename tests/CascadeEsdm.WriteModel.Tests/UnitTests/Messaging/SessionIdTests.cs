using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using FluentAssertions;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.Messaging;

public class SessionIdTests
{
    [Fact]
    public void Constructor_WithValidValue_SetsValue()
    {
        var sessionId = new SessionId("session-1");

        sessionId.Value.Should().Be("session-1");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithNullOrWhitespace_ThrowsArgumentException(string? value)
    {
        var act = () => new SessionId(value!);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void SessionId_Implements_IValueObjectOfString()
    {
        var sessionId = new SessionId("session-1");

        sessionId.Should().BeAssignableTo<CascadeEsdm.Contracts.ValueObjects.IValueObject<string>>();
    }
}
