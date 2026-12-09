using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using CascadeEsdm.WriteModel.Composition;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.Composition;

public class EventStreamPublisherBuilderTests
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
    public void AddEventStreamPublisher_WhenFeedNotRegistered_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IMessageSender>(Substitute.For<IMessageSender>());
        var builder = new WriteModelBuilder(services);

        var act = () => builder.AddEventStreamPublisher(configure: p => p.WithTopic("topic"));

        act.Should().Throw<InvalidOperationException>().WithMessage("*IEventStreamFeed*");
    }

    [Fact]
    public void AddEventStreamPublisher_WhenSenderNotRegistered_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddSingletonGeneric(typeof(IEventStreamFeed<>), typeof(FakeEventStreamFeed<>));
        var builder = new WriteModelBuilder(services);

        var act = () => builder.AddEventStreamPublisher(configure: p => p.WithTopic("topic"));

        act.Should().Throw<InvalidOperationException>().WithMessage("*IMessageSender*");
    }

    [Fact]
    public void AddEventStreamPublisher_WhenTopicNotConfigured_ThrowsInvalidOperationException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new WriteModelBuilder(services);

        var act = () => builder.AddEventStreamPublisher();

        act.Should().Throw<InvalidOperationException>().WithMessage("*WithTopic*");
    }

    [Fact]
    public void AddEventStreamPublisher_WhenAllDependenciesPresent_RegistersHostedService()
    {
        var services = CreateServicesWithDependencies();
        var builder = new WriteModelBuilder(services);

        builder.AddEventStreamPublisher(configure: p => p.WithTopic("topic"));

        services.Should().Contain(s => s.ServiceType == typeof(IHostedService));
    }

    [Fact]
    public void AddEventStreamPublisher_WhenCalledTwice_ThrowsInvalidOperationException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new WriteModelBuilder(services);

        builder.AddEventStreamPublisher(configure: p => p.WithTopic("topic"));
        var act = () => builder.AddEventStreamPublisher(configure: p => p.WithTopic("topic"));

        act.Should().Throw<InvalidOperationException>().WithMessage("*already registered*");
        services.Count(s => s.ServiceType == typeof(IHostedService)).Should().Be(1);
    }

    [Fact]
    public void AddEventStreamPublisher_WhenKeyedSenderMissing_ThrowsInvalidOperationException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new WriteModelBuilder(services);

        var act = () => builder.AddEventStreamPublisher("missing",
            configure: p => p.WithTopic("topic"));

        act.Should().Throw<InvalidOperationException>().WithMessage("*IMessageSender*'missing'*");
    }

    [Fact]
    public void AddEventStreamPublisher_WhenKeyedSenderRegistered_RegistersHostedService()
    {
        var services = CreateServicesWithDependencies();
        services.AddKeyedSingleton<IMessageSender>("orders", Substitute.For<IMessageSender>());
        var builder = new WriteModelBuilder(services);

        builder.AddEventStreamPublisher("orders", configure: p => p.WithTopic("topic"));

        services.Should().Contain(s => s.ServiceType == typeof(IHostedService));
    }

    [Fact]
    public void AddEventStreamPublisher_WhenResolved_ResolvesPublisherFromServiceProvider()
    {
        var services = CreateServicesWithDependencies();
        var builder = new WriteModelBuilder(services);
        builder.AddEventStreamPublisher(configure: p => p.WithTopic("topic"));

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
