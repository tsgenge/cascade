using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using FluentAssertions;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.Messaging;

public class MessageTests
{
    [Fact]
    public void Constructor_WithValidArguments_SetsBodyAndApplicationProperties()
    {
        var properties = new Dictionary<string, object> { ["key"] = "value" };

        var message = new Message("body", properties);

        message.Body.Should().Be("body");
        message.ApplicationProperties.Should().BeSameAs(properties);
    }

    [Fact]
    public void Constructor_WithNullBody_ThrowsArgumentNullException()
    {
        var act = () => new Message(null!, new Dictionary<string, object>());

        act.Should().Throw<ArgumentNullException>().WithParameterName("body");
    }

    [Fact]
    public void Constructor_WithNullApplicationProperties_ThrowsArgumentNullException()
    {
        var act = () => new Message("body", null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("applicationProperties");
    }
}
