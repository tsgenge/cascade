using CascadeEsdm.Contracts.Events;
using CascadeEsdm.ReadModel.Composition;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Tests.UnitTests.Projecting;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SharedKernel.Infrastructure.Messaging;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using System.Text.Json;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Composition;

public class ProjectionListenerBuilderTests
{
    [Fact]
    public void AddView_WhenViewAddedTwice_ThrowsInvalidOperationException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new ProjectionListenerBuilder(services);
        builder.AddView<ProjectionViewA>();

        var act = () => builder.AddView<ProjectionViewA>();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*already been added*Only one projector subscription*");
    }

    [Fact]
    public void AddView_WhenSubscriptionWhitespace_ThrowsArgumentException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new ProjectionListenerBuilder(services);

        var act = () => builder.AddView<ProjectionViewA>(" ");

        act.Should().Throw<ArgumentException>().WithMessage("*Subscription*");
    }

    [Fact]
    public void AddView_WhenSubscriptionAlreadyUsedIgnoringCase_ThrowsInvalidOperationException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new ProjectionListenerBuilder(services);
        builder.AddView<ProjectionViewA>("shared-subscription");

        var act = () => builder.AddView<ProjectionViewB>("SHARED-SUBSCRIPTION");

        act.Should().Throw<InvalidOperationException>().WithMessage("*already used*unique*");
    }

    [Fact]
    public void Build_WhenTopicMissing_ThrowsInvalidOperationException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new ProjectionListenerBuilder(services);
        builder.AddView<ProjectionViewA>();

        var act = () => builder.Build();

        act.Should().Throw<InvalidOperationException>().WithMessage("*WithTopic*");
    }

    [Fact]
    public void WithTopic_WhenWhitespace_ThrowsArgumentException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new ProjectionListenerBuilder(services);

        var act = () => builder.WithTopic(" ");

        act.Should().Throw<ArgumentException>().WithMessage("*Topic*");
    }

    [Fact]
    public void Build_WhenNoViews_ThrowsInvalidOperationException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new ProjectionListenerBuilder(services);
        builder.WithTopic("events");

        var act = () => builder.Build();

        act.Should().Throw<InvalidOperationException>().WithMessage("*AddView<TView>*");
    }

    [Fact]
    public void Build_WhenReceiverFactoryMissing_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IViewProjector<ProjectionViewA>>());
        var builder = new ProjectionListenerBuilder(services);
        builder.WithTopic("events").AddView<ProjectionViewA>();

        var act = () => builder.Build();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*IMessageReceiverFactory*UsingAzureServiceBusReceiverFactory*");
    }

    [Fact]
    public void Build_WhenNamedReceiverFactoryMissing_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IViewProjector<ProjectionViewA>>());
        var builder = new ProjectionListenerBuilder(services, "projection");
        builder.WithTopic("events").AddView<ProjectionViewA>();

        var act = () => builder.Build();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*key 'projection'*UsingAzureServiceBusReceiverFactory*matching name*");
    }

    [Fact]
    public void Build_WhenNamedReceiverFactoryRegistered_ResolvesKeyedFactory()
    {
        var services = new ServiceCollection();
        var receiverFactory = Substitute.For<IMessageReceiverFactory>();
        receiverFactory.CreateReceiver(Arg.Any<string>(), Arg.Any<string>())
            .Returns(_ => Substitute.For<IMessageReceiver>());
        services.AddKeyedSingleton<IMessageReceiverFactory>("projection", receiverFactory);
        services.AddSingleton(Substitute.For<IViewProjector<ProjectionViewA>>());
        var builder = new ProjectionListenerBuilder(services, "projection");
        builder.WithTopic("events").AddView<ProjectionViewA>().Build();
        using var provider = services.BuildServiceProvider();

        var hostedService = provider.GetServices<IHostedService>().Should().ContainSingle().Subject;

        hostedService.Should().NotBeNull();
        receiverFactory.Received(1).CreateReceiver("events", nameof(ProjectionViewA));
    }

    [Fact]
    public void AddProjectionListener_WhenNamed_UsesMatchingKeyedReceiverFactory()
    {
        var services = new ServiceCollection();
        var receiverFactory = Substitute.For<IMessageReceiverFactory>();
        receiverFactory.CreateReceiver(Arg.Any<string>(), Arg.Any<string>())
            .Returns(_ => Substitute.For<IMessageReceiver>());
        services.AddKeyedSingleton<IMessageReceiverFactory>("projection", receiverFactory);
        services.AddSingleton(Substitute.For<IViewProjector<ProjectionViewA>>());
        var readModelBuilder = CreateReadModelBuilder(services);

        var result = readModelBuilder.AddProjectionListener("projection", listener => listener
            .WithTopic("events")
            .AddView<ProjectionViewA>());
        using var provider = services.BuildServiceProvider();
        provider.GetServices<IHostedService>().Should().ContainSingle();

        result.Should().BeSameAs(readModelBuilder);
        receiverFactory.Received(1).CreateReceiver("events", nameof(ProjectionViewA));
    }

    [Fact]
    public void Build_WhenProjectorMissing_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IMessageReceiverFactory>());
        var builder = new ProjectionListenerBuilder(services);
        builder.WithTopic("events").AddView<ProjectionViewA>();

        var act = () => builder.Build();

        act.Should().Throw<InvalidOperationException>().WithMessage("*IViewProjector<ProjectionViewA>*UsingProjection*");
    }

    [Fact]
    public void Build_WhenProjectorRegisteredAsOpenGeneric_DoesNotThrow()
    {
        var services = new ServiceCollection();
        services.AddSingleton(Substitute.For<IMessageReceiverFactory>());
        services.AddScoped(typeof(IViewProjector<>), typeof(FakeProjector<>));
        var builder = new ProjectionListenerBuilder(services);
        builder.WithTopic("events").AddView<ProjectionViewA>();

        var act = () => builder.Build();

        act.Should().NotThrow();
    }

    [Fact]
    public void Build_WhenCalledTwice_ThrowsInvalidOperationException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new ProjectionListenerBuilder(services);
        builder.WithTopic("events").AddView<ProjectionViewA>();
        builder.Build();

        var secondBuilder = new ProjectionListenerBuilder(services);
        secondBuilder.WithTopic("events").AddView<ProjectionViewB>();
        var act = () => secondBuilder.Build();

        act.Should().Throw<InvalidOperationException>().WithMessage("*already registered*only be called once*");
        services.Count(s => s.ServiceType == typeof(IHostedService)).Should().Be(1);
    }

    [Fact]
    public void Build_WhenValid_RegistersOneHostedService()
    {
        var services = CreateServicesWithDependencies();
        var builder = new ProjectionListenerBuilder(services);

        builder.WithTopic("events").AddView<ProjectionViewA>().Build();

        services.Count(s => s.ServiceType == typeof(IHostedService)).Should().Be(1);
    }

    [Fact]
    public void Build_WhenResolved_CreatesOneReceiverPerViewOnSameTopicWithViewSubscriptions()
    {
        var services = CreateServicesWithDependencies(out var receiverFactory);
        receiverFactory.CreateReceiver(Arg.Any<string>(), Arg.Any<string>())
            .Returns(_ => Substitute.For<IMessageReceiver>());
        var builder = new ProjectionListenerBuilder(services);
        builder.WithTopic("events")
            .AddView<ProjectionViewA>()
            .AddView<ProjectionViewB>("custom-b")
            .Build();
        using var provider = services.BuildServiceProvider();

        var hostedService = provider.GetServices<IHostedService>().Should().ContainSingle().Subject;

        hostedService.Should().NotBeNull();
        receiverFactory.Received(1).CreateReceiver("events", nameof(ProjectionViewA));
        receiverFactory.Received(1).CreateReceiver("events", "custom-b");
    }

    [Fact]
    public void AddProjectionListener_WhenValid_ReturnsBuilderAndRegistersHostedService()
    {
        var services = CreateServicesWithDependencies();
        using var providerForBuilder = services.BuildServiceProvider();
        var readModelBuilder = CreateReadModelBuilder(services);

        var result = readModelBuilder.AddProjectionListener(listener => listener
            .WithTopic("events")
            .AddView<ProjectionViewA>());

        result.Should().BeSameAs(readModelBuilder);
        services.Count(s => s.ServiceType == typeof(IHostedService)).Should().Be(1);
    }

    [Fact]
    public void AddProjectionListener_WhenConfigureOmitted_ThrowsValidationException()
    {
        var services = CreateServicesWithDependencies();
        var readModelBuilder = CreateReadModelBuilder(services);

        var act = () => readModelBuilder.AddProjectionListener();

        act.Should().Throw<InvalidOperationException>().WithMessage("*WithTopic*");
    }

    [Fact]
    public void AddProjectionListener_WhenBuilderNull_ThrowsArgumentNullException()
    {
        var act = () => ProjectionListenerReadModelBuilderExtensions.AddProjectionListener(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void WithSerialisationSettings_WhenNull_ThrowsArgumentNullException()
    {
        var services = CreateServicesWithDependencies();
        var builder = new ProjectionListenerBuilder(services);

        var act = () => builder.WithSerialisationSettings(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_WhenServicesNull_ThrowsArgumentNullException()
    {
        var act = () => new ProjectionListenerBuilder(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ViewRegistration_WhenCreated_UsesViewTypeSubscriptionAndEndpointFactory()
    {
        var registration = ProjectionListenerViewRegistration.Create<ProjectionViewA>("sub");
        var receiver = Substitute.For<IMessageReceiver>();

        var endpoint = registration.CreateEndpoint(receiver);

        registration.ViewType.Should().Be(typeof(ProjectionViewA));
        registration.Subscription.Should().Be("sub");
        endpoint.Receiver.Should().BeSameAs(receiver);
        endpoint.Subscription.Should().Be("sub");
        endpoint.ViewType.Should().Be(typeof(ProjectionViewA));
    }

    private static ServiceCollection CreateServicesWithDependencies()
    {
        return CreateServicesWithDependencies(out _);
    }

    private static ServiceCollection CreateServicesWithDependencies(out IMessageReceiverFactory receiverFactory)
    {
        var services = new ServiceCollection();
        receiverFactory = Substitute.For<IMessageReceiverFactory>();
        services.AddSingleton(receiverFactory);
        services.AddSingleton(Substitute.For<IViewProjector<ProjectionViewA>>());
        services.AddSingleton(Substitute.For<IViewProjector<ProjectionViewB>>());
        return services;
    }

    private static CascadeEsdm.SharedKernel.Composition.ReadModelBuilder CreateReadModelBuilder(IServiceCollection services)
    {
        CascadeEsdm.SharedKernel.Composition.ReadModelBuilder? readModelBuilder = null;
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(_ => { })
            .WithReadModel(builder =>
            {
                readModelBuilder = builder;
            }));
        return readModelBuilder!;
    }

    private class FakeProjector<TView> : IViewProjector<TView>
        where TView : class, IView
    {
        public Task<ProjectionResult<TView>> ProjectAsync(EventEnvelope @event)
        {
            return Task.FromResult(new ProjectionResult<TView>(ProjectionOutcome.NotApplicable));
        }
    }
}
