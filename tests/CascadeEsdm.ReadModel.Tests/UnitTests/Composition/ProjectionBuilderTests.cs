using CascadeEsdm.ReadModel.Composition;
using CascadeEsdm.ReadModel.Infrastructure;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Projecting.Configuration;
using CascadeEsdm.ReadModel.Projecting.Decorators;
using CascadeEsdm.ReadModel.Tests.UnitTests.Projecting;
using CascadeEsdm.SharedKernel.Infrastructure.Concurrency;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Composition;

public class ProjectionBuilderTests
{
    [Fact]
    public void Constructor_WhenServicesNull_ThrowsArgumentNullException()
    {
        var act = () => new ProjectionBuilder(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AddView_WhenFirstViewRegistered_AddsViewAndProjectionStore()
    {
        var services = new ServiceCollection();
        var builder = new ProjectionBuilder(services);

        builder.AddView<ProjectionViewA, TestContainerDefinition>();

        builder.Views.Should().ContainSingle().Which.Should().Be(typeof(ProjectionViewA));
        services.Count(descriptor => descriptor.ServiceType == typeof(IViewProjectionStore<ProjectionViewA>))
            .Should().Be(1);
    }

    [Fact]
    public void AddView_WhenSameViewRegisteredAgain_DoesNotDuplicateViewOrProjectionStore()
    {
        var services = new ServiceCollection();
        var builder = new ProjectionBuilder(services);

        builder.AddView<ProjectionViewA, TestContainerDefinition>();
        builder.AddView<ProjectionViewA, TestContainerDefinition>();

        builder.Views.Should().ContainSingle();
        services.Count(descriptor => descriptor.ServiceType == typeof(IViewProjectionStore<ProjectionViewA>))
            .Should().Be(1);
    }

    [Fact]
    public void AddView_WhenViewTypeDoesNotImplementIView_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        var builder = new ProjectionBuilder(services);

        var act = () => builder.AddView(typeof(string), typeof(TestContainerDefinition));

        act.Should().Throw<InvalidOperationException>().WithMessage("*does not implement IView*");
    }

    [Fact]
    public void AddView_WhenContainerTypeDoesNotImplementContainerDefinition_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        var builder = new ProjectionBuilder(services);

        var act = () => builder.AddView(typeof(ProjectionViewA), typeof(string));

        act.Should().Throw<InvalidOperationException>().WithMessage("*does not implement IDocumentContainerDefinition*");
    }

    [Fact]
    public void AddViewsFromAssembly_WhenContainerResolved_RegistersDiscoveredViews()
    {
        var services = new ServiceCollection();
        var builder = new ProjectionBuilder(services);

        builder.AddViewsFromAssembly<ProjectionViewA>(_ => typeof(TestContainerDefinition));

        builder.Views.Should().Contain(typeof(ProjectionViewA));
        builder.Views.Should().Contain(typeof(ProjectionViewB));
        services.Count(descriptor => descriptor.ServiceType == typeof(IViewProjectionStore<ProjectionViewA>))
            .Should().Be(1);
    }

    [Fact]
    public void AddViewsFromAssembly_WhenContainerMissing_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        var builder = new ProjectionBuilder(services);

        var act = () => builder.AddViewsFromAssembly<ProjectionViewA>(_ => null);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Could not determine Document Container Type*");
    }

    [Fact]
    public void UsingProjection_WhenNotificationServiceMissing_ThrowsInvalidOperationException()
    {
        var services = CreateCompositionServices(registerNotificationService: false);

        var act = () => Compose(services);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*ViewNotificationService*WithInfrastructure*");
    }

    [Fact]
    public void UsingProjection_WhenComposed_CanResolveDecoratedClosedProjectorPipeline()
    {
        var services = CreateCompositionServices();
        Compose(services);
        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        var act = () => scope.ServiceProvider.GetRequiredService<IViewProjector<ProjectionViewA>>();

        var projector = act.Should().NotThrow().Subject;
        projector.Should().BeOfType<ProjectorTelemetryDecorator<ProjectionViewA>>();
        scope.ServiceProvider.GetRequiredService<IViewEventRegister<ProjectionViewA>>()
            .GetEvents().Should().Contain(typeof(ProjectionTestEvent));
    }

    [Fact]
    public void UsingProjection_WhenComposed_RegistersSupportingOpenGenericServicesWithoutOpenGenericProjector()
    {
        var services = CreateCompositionServices();
        Compose(services);

        services.Should().Contain(descriptor =>
            descriptor.ServiceType == typeof(IViewEventMapper<>) && descriptor.ImplementationType == typeof(ViewEventMapper<>));
        services.Should().Contain(descriptor =>
            descriptor.ServiceType == typeof(IViewEventRegister<>) && descriptor.ImplementationType == typeof(ViewEventRegister<>));
        services.Should().Contain(descriptor =>
            descriptor.ServiceType == typeof(IEventCapabilityEvaluator<>) && descriptor.ImplementationType == typeof(EventCapabilityEvaluator<>));
        services.Should().Contain(descriptor =>
            descriptor.ServiceType == typeof(IViewCapabilityEvaluator<>) && descriptor.ImplementationType == typeof(ViewCapabilityEvaluator<>));
        services.Should().Contain(descriptor =>
            descriptor.ServiceType == typeof(IViewSequenceStore<>) && descriptor.ImplementationType == typeof(SequenceStore<>));
        services.Should().Contain(descriptor =>
            descriptor.ServiceType == typeof(IProjectionPartitionLocator<>) && descriptor.ImplementationType == typeof(ProjectionPartitionLocator<>));
        services.Should().NotContain(descriptor =>
            descriptor.ServiceType == typeof(IViewProjector<>));
    }

    private static void Compose(IServiceCollection services)
    {
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(_ => { })
            .WithReadModel(read => read
                .UsingProjection(projection => projection
                    .AddView<ProjectionViewA, TestContainerDefinition>())));
    }

    private static ServiceCollection CreateCompositionServices(bool registerNotificationService = true)
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        if (registerNotificationService) {
            services.AddSingleton(Substitute.For<IViewNotificationService>());
        }

        services.AddSingleton(Substitute.For<IDistributedLockProvider>());
        services.AddSingleton(Substitute.For<IPartitionedContainer<TestContainerDefinition>>());
        services.AddSingleton(Substitute.For<ITableStore<SequenceStore<ProjectionViewA>.SequenceEntity>>());
        return services;
    }

    public sealed class TestContainerDefinition : IDocumentContainerDefinition
    {
        public string Name => "test-container";
        public int TimeToLive => -1;
    }
}

internal class ProjectionViewAConfiguration : ViewProfileConfiguration<ProjectionViewA>
{
    protected override void Configure(ViewEventBuilder<ProjectionViewA> builder)
    {
        var config = builder.UsesStaticPartitionKey();

        config.For<ProjectionTestEvent>()
            .UsingRowLocator((e, o) => new(nameof(ProjectionViewA.Id), e.Id))
            .AddsNewRow((e, o) => e.Id);
    }
}
