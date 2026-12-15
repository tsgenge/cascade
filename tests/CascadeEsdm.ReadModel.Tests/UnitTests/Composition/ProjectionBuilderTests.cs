using CascadeEsdm.ReadModel.Composition;
using CascadeEsdm.ReadModel.Infrastructure;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Projecting.Configuration;
using CascadeEsdm.ReadModel.Projecting.Decorators;
using CascadeEsdm.ReadModel.Tests.UnitTests.Projecting;
using CascadeEsdm.ReadModel.UnitTests.UnitTests.Projecting;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SharedKernel.Infrastructure.Concurrency;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using System.Reflection;
using System.Reflection.Emit;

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
    public void UsingProjection_WhenViewMissingConfiguration_ThrowsBootstrappingException()
    {
        var services = CreateCompositionServices();

        var act = () => Compose(services, projection => projection
            .AddView(typeof(UnconfiguredViewOne), typeof(TestContainerDefinition)));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*must have at least one concrete ViewProfileConfiguration*same assembly*")
            .WithMessage($"*{typeof(UnconfiguredViewOne).FullName}*");
    }

    [Fact]
    public void UsingProjection_WhenConfigurationIsOutsideViewAssembly_ThrowsBootstrappingException()
    {
        var services = CreateCompositionServices();
        var externalConfigurationType = CreateExternalConfigurationType();

        typeof(ViewProfileConfiguration<UnconfiguredViewOne>).IsAssignableFrom(externalConfigurationType)
            .Should().BeTrue();
        (externalConfigurationType.Assembly != typeof(UnconfiguredViewOne).Assembly).Should().BeTrue();

        var act = () => Compose(services, projection => projection
            .AddView(typeof(UnconfiguredViewOne), typeof(TestContainerDefinition)));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*same assembly*")
            .WithMessage($"*{typeof(UnconfiguredViewOne).FullName}*");
    }

    [Fact]
    public void UsingProjection_WhenMultipleViewsMissingConfiguration_ThrowsCollatedBootstrappingException()
    {
        var services = CreateCompositionServices();

        var act = () => Compose(services, projection => projection
            .AddView(typeof(UnconfiguredViewOne), typeof(TestContainerDefinition))
            .AddView<ProjectionViewA, TestContainerDefinition>()
            .AddView(typeof(UnconfiguredViewTwo), typeof(TestContainerDefinition)));

        var assertion = act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Missing configuration for:*");
        assertion.Which.Message.Should().Contain($"- {typeof(UnconfiguredViewOne).FullName}");
        assertion.Which.Message.Should().Contain($"- {typeof(UnconfiguredViewTwo).FullName}");
        assertion.Which.Message.Should().NotContain($"- {typeof(ProjectionViewA).FullName}");
    }

    [Fact]
    public void UsingProjection_WhenViewsAddedFromAssembly_AllDiscoveredViewsHaveConfigurations()
    {
        var services = CreateCompositionServices();

        var act = () => Compose(services, projection => projection
            .AddViewsFromAssembly<ProjectionViewA>(_ => typeof(TestContainerDefinition)));

        act.Should().NotThrow();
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

    private static Type CreateExternalConfigurationType()
    {
        var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("ProjectionBuilderExternalConfiguration"),
            AssemblyBuilderAccess.Run);
        var moduleBuilder = assemblyBuilder.DefineDynamicModule("ProjectionBuilderExternalConfiguration");
        var parentType = typeof(ViewProfileConfiguration<UnconfiguredViewOne>);
        var typeBuilder = moduleBuilder.DefineType(
            "ExternalUnconfiguredViewOneConfiguration",
            TypeAttributes.Public,
            parentType);
        var configureMethod = parentType.GetMethod("Configure", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var methodBuilder = typeBuilder.DefineMethod(
            configureMethod.Name,
            MethodAttributes.Family | MethodAttributes.Virtual | MethodAttributes.HideBySig,
            configureMethod.ReturnType,
            configureMethod.GetParameters().Select(parameter => parameter.ParameterType).ToArray());
        methodBuilder.GetILGenerator().Emit(OpCodes.Ret);
        typeBuilder.DefineMethodOverride(methodBuilder, configureMethod);
        return typeBuilder.CreateType()!;
    }

    private static void Compose(IServiceCollection services)
    {
        Compose(services, projection => projection
            .AddView<ProjectionViewA, TestContainerDefinition>());
    }

    private static void Compose(IServiceCollection services, Action<ProjectionBuilder> configureProjection)
    {
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(_ => { })
            .WithReadModel(read => read
                .UsingProjection(configureProjection)));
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

    public abstract class UnconfiguredViewBase : IView
    {
        public abstract Guid Id { get; set; }
        public abstract Guid? ParentId { get; set; }
        public abstract DateTimeOffset Created { get; set; }
        public abstract DateTimeOffset Modified { get; set; }
        public abstract IList<string> ClientPermissions { get; set; }
    }

    public abstract class UnconfiguredViewOne : UnconfiguredViewBase
    {
    }

    public abstract class UnconfiguredViewTwo : UnconfiguredViewBase
    {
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

internal class ProjectionViewBConfiguration : ViewProfileConfiguration<ProjectionViewB>
{
    protected override void Configure(ViewEventBuilder<ProjectionViewB> builder)
    {
        var config = builder.UsesStaticPartitionKey();

        config.For<ProjectionTestEvent>()
            .UsingRowLocator((e, o) => new(nameof(ProjectionViewB.Id), e.Id))
            .AddsNewRow((e, o) => e.Id);
    }
}

internal class TestViewConfiguration : ViewProfileConfiguration<TestView>
{
    protected override void Configure(ViewEventBuilder<TestView> builder)
    {
        var config = builder.UsesStaticPartitionKey();

        config.For<TestEvent>()
            .UsingRowLocator((e, o) => new(nameof(TestView.Id), o?.Subject.Id ?? Guid.Empty))
            .AddsNewRow((e, o) => o?.Subject.Id ?? Guid.Empty);
    }
}

internal class AuthoredTestViewConfiguration : ViewProfileConfiguration<AuthoredTestView>
{
    protected override void Configure(ViewEventBuilder<AuthoredTestView> builder)
    {
        var config = builder.UsesStaticPartitionKey();

        config.For<TestEvent>()
            .UsingRowLocator((e, o) => new(nameof(AuthoredTestView.Id), o?.Subject.Id ?? Guid.Empty))
            .AddsNewRow((e, o) => o?.Subject.Id ?? Guid.Empty);
    }
}
