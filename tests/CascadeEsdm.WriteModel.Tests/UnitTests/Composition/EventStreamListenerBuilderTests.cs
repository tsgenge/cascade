using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using CascadeEsdm.WriteModel.Composition;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.Composition;

public class EventStreamListenerBuilderTests
{
    private static ServiceCollection CreateServicesWithDependencies()
    {
        var services = new ServiceCollection();
        services.AddSingletonGeneric(typeof(IEventStreamFeed<>), typeof(FakeEventStreamFeed<>));
        services.AddSingleton<IMessageSender>(Substitute.For<IMessageSender>());
        services.AddLogging();
        return services;
    }

    [Fact]
    public void AddEventStreamListener_WhenFeedNotRegistered_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IMessageSender>(Substitute.For<IMessageSender>());
        var builder = new WriteModelBuilder(services);

        var act = () => builder.AddEventStreamListener(configure: l => l.WithTopic("topic"));

        act.Should().Throw<InvalidOperationException>().WithMessage("*IEventStreamFeed*");
    }

    [Fact]
    public void AddEventStreamListener_WhenSenderNotRegistered_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddSingletonGeneric(typeof(IEventStreamFeed<>), typeof(FakeEventStreamFeed<>));
        var builder = new WriteModelBuilder(services);

        var act = () => builder.AddEventStreamListener(configure: l => l.WithTopic("topic"));

        act.Should().Throw<InvalidOperationException>().WithMessage("*IMessageSender*");
    }

    [Fact]
    public void AddEventStreamListener_WhenTopicNotConfigured_ThrowsInvalidOperationException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new WriteModelBuilder(services);

        var act = () => builder.AddEventStreamListener();

        act.Should().Throw<InvalidOperationException>().WithMessage("*WithTopic*");
    }

    [Fact]
    public void AddEventStreamListener_WhenAllDependenciesPresent_RegistersHostedService()
    {
        var services = CreateServicesWithDependencies();
        var builder = new WriteModelBuilder(services);

        builder.AddEventStreamListener(configure: l => l.WithTopic("topic"));

        services.Should().Contain(s => s.ServiceType == typeof(IHostedService));
    }

    [Fact]
    public void AddEventStreamListener_WhenCalledTwice_ThrowsInvalidOperationException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new WriteModelBuilder(services);

        builder.AddEventStreamListener(configure: l => l.WithTopic("topic"));
        var act = () => builder.AddEventStreamListener(configure: l => l.WithTopic("topic"));

        act.Should().Throw<InvalidOperationException>().WithMessage("*already registered*");
        services.Count(s => s.ServiceType == typeof(IHostedService)).Should().Be(1);
    }

    [Fact]
    public void AddEventStreamListener_WhenKeyedSenderMissing_ThrowsInvalidOperationException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new WriteModelBuilder(services);

        var act = () => builder.AddEventStreamListener("missing",
            configure: l => l.WithTopic("topic"));

        act.Should().Throw<InvalidOperationException>().WithMessage("*IMessageSender*'missing'*");
    }

    [Fact]
    public void AddEventStreamListener_WhenKeyedSenderRegistered_RegistersHostedService()
    {
        var services = CreateServicesWithDependencies();
        services.AddKeyedSingleton<IMessageSender>("orders", Substitute.For<IMessageSender>());
        var builder = new WriteModelBuilder(services);

        builder.AddEventStreamListener("orders", configure: l => l.WithTopic("topic"));

        services.Should().Contain(s => s.ServiceType == typeof(IHostedService));
    }

    [Fact]
    public void AddEventStreamListener_WhenResolved_ResolvesListenerFromServiceProvider()
    {
        var services = CreateServicesWithDependencies();
        var builder = new WriteModelBuilder(services);
        builder.AddEventStreamListener(configure: l => l.WithTopic("topic"));

        var provider = services.BuildServiceProvider();
        var hostedService = provider.GetServices<IHostedService>().Should().ContainSingle().Subject;

        hostedService.Should().NotBeNull();
    }

    private class FakeEventStreamFeed<TDocument> : IEventStreamFeed<TDocument>
        where TDocument : class, IDocument
    {
        public Task StartAsync(Func<IReadOnlyList<TDocument>, CancellationToken, Task> handler,
            CancellationToken cancellationToken) => Task.CompletedTask;

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
