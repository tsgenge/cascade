using CascadeEsdm.WriteModel.Composition;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.Composition;

public class EventStreamPublisherBuilderOptionsTests
{
    [Fact]
    public void WithTopic_WhenTopicNameIsEmpty_ThrowsArgumentException()
    {
        var builder = new EventStreamPublisherBuilder(new ServiceCollection());

        var act = () => builder.WithTopic(" ");

        act.Should().Throw<ArgumentException>().WithParameterName("topicName");
    }

    [Fact]
    public void WithTopic_WhenUsingFactory_ReturnsBuilderForChaining()
    {
        var builder = new EventStreamPublisherBuilder(new ServiceCollection());

        var result = builder.WithTopic(_ => "orders");

        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void WithTopic_WhenFactoryIsNull_ThrowsArgumentNullException()
    {
        var builder = new EventStreamPublisherBuilder(new ServiceCollection());

        var act = () => builder.WithTopic((Func<CascadeEsdm.Contracts.Events.EventEnvelope, string>)null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("topicFactory");
    }

    [Fact]
    public void WithSessionIdProvider_ReturnsBuilderForChaining()
    {
        var builder = new EventStreamPublisherBuilder(new ServiceCollection());

        var result = builder.WithSessionIdProvider(_ => "session");

        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void WithSerialisationSettings_ReturnsBuilderForChaining()
    {
        var builder = new EventStreamPublisherBuilder(new ServiceCollection());

        var result = builder.WithSerialisationSettings(new JsonSerializerOptions());

        result.Should().BeSameAs(builder);
    }

    [Fact]
    public void WithSerialisationSettings_WhenOptionsAreNull_ThrowsArgumentNullException()
    {
        var builder = new EventStreamPublisherBuilder(new ServiceCollection());

        var act = () => builder.WithSerialisationSettings(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("options");
    }
}
