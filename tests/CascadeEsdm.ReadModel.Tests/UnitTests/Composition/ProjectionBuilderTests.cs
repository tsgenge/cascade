using AutoMapper;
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
        var services = CreateBuilderServices();
        var builder = new ProjectionBuilder(services);

        builder.AddView<ProjectionViewA>();
        builder.ValidateAndRegisterViews();

        builder.Views.Should().ContainSingle().Which.Should().Be(typeof(ProjectionViewA));
        var descriptor = services.Should().ContainSingle(d =>
                d.ServiceType == typeof(IViewProjectionStore<ProjectionViewA>))
            .Subject;
        descriptor.ImplementationType.Should().Be(typeof(ViewProjectionStore<ProjectionViewA, TestContainerDefinition>));
    }

    [Fact]
    public void AddView_WhenSameViewRegisteredAgain_DoesNotDuplicateViewOrProjectionStore()
    {
        var services = CreateBuilderServices();
        var builder = new ProjectionBuilder(services);

        builder.AddView<ProjectionViewA>();
        builder.AddView<ProjectionViewA>();
        builder.ValidateAndRegisterViews();

        builder.Views.Should().ContainSingle();
        services.Count(descriptor => descriptor.ServiceType == typeof(IViewProjectionStore<ProjectionViewA>))
            .Should().Be(1);
    }

    [Fact]
    public void AddView_WhenViewTypeDoesNotImplementIView_ThrowsInvalidOperationException()
    {
        var services = CreateBuilderServices();
        var builder = new ProjectionBuilder(services);

        var act = () => builder.AddView(typeof(string));

        act.Should().Throw<InvalidOperationException>().WithMessage("*does not implement IView*");
    }

    [Fact]
    public void AddViewsFromAssembly_WhenViewsDiscovered_RegistersContainerlessViews()
    {
        var viewType = CreateDynamicViewType("AssemblyScanSuccess", configurationCount: 1);
        var services = CreateBuilderServices();
        var builder = new ProjectionBuilder(services);

        InvokeAddViewsFromAssembly(builder, viewType);
        builder.ValidateAndRegisterViews();

        builder.Views.Should().Contain(viewType);
        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IViewProjectionStore<>).MakeGenericType(viewType) &&
            d.ImplementationType == typeof(ViewProjectionStore<,>).MakeGenericType(viewType, typeof(TestContainerDefinition)));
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
    public void UsingProjection_WhenViewMissingConfiguration_ThrowsAggregateBootstrappingException()
    {
        var services = CreateCompositionServices();

        var act = () => Compose(services, projection => projection
            .AddView(typeof(UnconfiguredViewOne)));

        var assertion = act.Should().Throw<AggregateException>()
            .WithMessage("*exactly one concrete ViewProfileConfiguration*same assembly*");
        assertion.Which.InnerExceptions.Should().ContainSingle()
            .Which.Message.Should().Contain($"View {typeof(UnconfiguredViewOne).FullName}")
            .And.Contain("none were found");
    }

    [Fact]
    public void UsingProjection_WhenConfigurationIsOutsideViewAssembly_ThrowsAggregateBootstrappingException()
    {
        var services = CreateCompositionServices();
        var externalConfigurationType = CreateExternalConfigurationType();

        typeof(ViewProfileConfiguration<UnconfiguredViewOne>).IsAssignableFrom(externalConfigurationType)
            .Should().BeTrue();
        (externalConfigurationType.Assembly != typeof(UnconfiguredViewOne).Assembly).Should().BeTrue();

        var act = () => Compose(services, projection => projection
            .AddView(typeof(UnconfiguredViewOne)));

        act.Should().Throw<AggregateException>()
            .Which.InnerExceptions.Should().ContainSingle()
            .Which.Message.Should().Contain("same assembly")
            .And.Contain(typeof(UnconfiguredViewOne).FullName!);
    }

    [Fact]
    public void UsingProjection_WhenMultipleViewsMissingConfiguration_CollatesDeterministically()
    {
        var services = CreateCompositionServices();

        var act = () => Compose(services, projection => projection
            .AddView(typeof(UnconfiguredViewTwo))
            .AddView<ProjectionViewA>()
            .AddView(typeof(UnconfiguredViewOne)));

        var assertion = act.Should().Throw<AggregateException>()
            .WithMessage("*exactly one concrete ViewProfileConfiguration*");
        var messages = assertion.Which.InnerExceptions.Select(e => e.Message).ToArray();
        messages.Should().HaveCount(2);
        messages[0].Should().Contain(typeof(UnconfiguredViewOne).FullName);
        messages[1].Should().Contain(typeof(UnconfiguredViewTwo).FullName);
        messages.Should().OnlyContain(m => !m.Contains(typeof(ProjectionViewA).FullName!));
    }

    [Fact]
    public void UsingProjection_WhenViewHasMultipleConfigurations_ReportsDuplicateTypes()
    {
        var viewType = CreateDynamicViewType("DuplicateConfigurationView", configurationCount: 2);
        var services = CreateCompositionServices();

        var act = () => Compose(services, projection => projection.AddView(viewType));

        var assertion = act.Should().Throw<AggregateException>();
        var inner = assertion.Which.InnerExceptions.Should().ContainSingle().Subject;
        inner.Message.Should().Contain($"View {viewType.FullName}");
        inner.Message.Should().Contain("multiple configurations were found");
        inner.Message.Should().Contain("DuplicateConfigurationViewConfiguration0");
        inner.Message.Should().Contain("DuplicateConfigurationViewConfiguration1");
        inner.Message.IndexOf("DuplicateConfigurationViewConfiguration0", StringComparison.Ordinal)
            .Should().BeLessThan(inner.Message.IndexOf("DuplicateConfigurationViewConfiguration1", StringComparison.Ordinal));
    }

    [Fact]
    public void UsingProjection_WhenMissingAndDuplicateConfigurationsExist_CollatesAllViolations()
    {
        var duplicateViewType = CreateDynamicViewType("MixedDuplicateConfigurationView", configurationCount: 2);
        var services = CreateCompositionServices();

        var act = () => Compose(services, projection => projection
            .AddView(duplicateViewType)
            .AddView<ProjectionViewA>()
            .AddView(typeof(UnconfiguredViewOne)));

        var assertion = act.Should().Throw<AggregateException>();
        var messages = assertion.Which.InnerExceptions.Select(e => e.Message).ToArray();
        messages.Should().HaveCount(2);
        messages.Should().Contain(m => m.Contains(typeof(UnconfiguredViewOne).FullName!) && m.Contains("none were found"));
        messages.Should().Contain(m => m.Contains(duplicateViewType.FullName!) && m.Contains("multiple configurations"));
        messages.Should().OnlyContain(m => !m.Contains(typeof(ProjectionViewA).FullName!));
    }

    [Fact]
    public void UsingProjection_WhenSingleConfigurationExists_RegistersConfigurationAndProjectionStore()
    {
        var services = CreateCompositionServices();

        var act = () => Compose(services);

        act.Should().NotThrow();
        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IViewProfileConfiguration<ProjectionViewA>) &&
            d.ImplementationType == typeof(ProjectionViewAConfiguration));
        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IViewProjectionStore<ProjectionViewA>) &&
            d.ImplementationType == typeof(ViewProjectionStore<ProjectionViewA, TestContainerDefinition>));
    }

    [Fact]
    public void UsingProjection_WhenViewsAddedFromAssembly_UsesRegisteredViewContainer()
    {
        var viewType = CreateDynamicViewType("CompositionAssemblyScanSuccess", configurationCount: 1);
        var services = CreateCompositionServices();

        var act = () => Compose(services, projection => InvokeAddViewsFromAssembly(projection, viewType));

        act.Should().NotThrow();
        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IViewProjectionStore<>).MakeGenericType(viewType) &&
            d.ImplementationType == typeof(ViewProjectionStore<,>).MakeGenericType(viewType, typeof(TestContainerDefinition)));
    }

    [Fact]
    public void UsingProjection_WhenViewContainerMissing_ThrowsBootstrappingException()
    {
        var services = CreateCompositionServices(registerViewContainer: false);

        var act = () => Compose(services);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Exactly one IViewContainerDefinition*WithViewContainer<TContainer>*");
    }

    [Fact]
    public void UsingProjection_WhenViewContainerRegisteredAsInstance_UsesInstanceImplementationType()
    {
        var services = CreateCompositionServices(registerViewContainer: false);
        services.AddSingleton<IViewContainerDefinition>(new TestContainerDefinition());

        var act = () => Compose(services);

        act.Should().NotThrow();
        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IViewProjectionStore<ProjectionViewA>) &&
            d.ImplementationType == typeof(ViewProjectionStore<ProjectionViewA, TestContainerDefinition>));
    }

    [Fact]
    public void UsingProjection_WhenMultipleViewContainersRegistered_ThrowsBootstrappingException()
    {
        var services = CreateCompositionServices();
        services.AddSingleton<IViewContainerDefinition>(new OtherTestContainerDefinition());
        services.AddTransient<IViewContainerDefinition>(_ => new TestContainerDefinition());

        var act = () => Compose(services);

        var assertion = act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Exactly one IViewContainerDefinition*3 registrations*WithViewContainer<TContainer>*");
        assertion.Which.Message.Should().Contain(typeof(TestContainerDefinition).FullName);
        assertion.Which.Message.Should().Contain(typeof(OtherTestContainerDefinition).FullName);
        assertion.Which.Message.Should().Contain("factory registration without a discoverable implementation type");
    }

    [Fact]
    public void UsingProjection_WhenOnlyEventStreamContainerRegistered_DoesNotTreatItAsViewContainer()
    {
        var services = CreateCompositionServices(registerViewContainer: false);
        services.AddTransient<IEventStreamContainer, TestEventStreamContainerDefinition>();

        var act = () => Compose(services);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Exactly one IViewContainerDefinition*WithViewContainer<TContainer>*");
    }

    [Fact]
    public void UsingProjection_WhenViewContainerRegistrationDoesNotExposeImplementationType_ThrowsBootstrappingException()
    {
        var services = CreateCompositionServices(registerViewContainer: false);
        services.AddTransient<IViewContainerDefinition>(_ => new TestContainerDefinition());

        var act = () => Compose(services);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*must expose an implementation type*WithViewContainer<TContainer>*");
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

    [Fact]
    public void UsingProjection_WhenLoggerFactoryNotRegistered_MapperConfigurationUsesNullLoggerFallback()
    {
        var services = CreateCompositionServices(registerLoggerFactory: false);
        Compose(services);
        using var provider = services.BuildServiceProvider(validateScopes: true);

        var act = () => provider.GetRequiredService<MapperConfiguration>();

        act.Should().NotThrow();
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
        OverrideConfigure(typeBuilder, parentType);
        return typeBuilder.CreateType()!;
    }

    private static Type CreateDynamicViewType(string name, int configurationCount)
    {
        var assemblyBuilder = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName(name + "Assembly"),
            AssemblyBuilderAccess.Run);
        var moduleBuilder = assemblyBuilder.DefineDynamicModule(name + "Module");
        var viewTypeBuilder = moduleBuilder.DefineType(
            name,
            TypeAttributes.Public,
            typeof(DynamicViewBase));
        var viewType = viewTypeBuilder.CreateType()!;
        moduleBuilder.DefineType(
                name + "AbstractView",
                TypeAttributes.Public | TypeAttributes.Abstract,
                typeof(DynamicViewBase))
            .CreateType();

        for (var index = 0; index < configurationCount; index++) {
            var parentType = typeof(ViewProfileConfiguration<>).MakeGenericType(viewType);
            var configurationTypeBuilder = moduleBuilder.DefineType(
                $"{name}Configuration{index}",
                TypeAttributes.Public,
                parentType);
            OverrideConfigure(configurationTypeBuilder, parentType);
            configurationTypeBuilder.CreateType();
        }

        return viewType;
    }

    private static void OverrideConfigure(TypeBuilder typeBuilder, Type parentType)
    {
        var configureMethod = parentType.GetMethod("Configure", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var methodBuilder = typeBuilder.DefineMethod(
            configureMethod.Name,
            MethodAttributes.Family | MethodAttributes.Virtual | MethodAttributes.HideBySig,
            configureMethod.ReturnType,
            configureMethod.GetParameters().Select(parameter => parameter.ParameterType).ToArray());
        methodBuilder.GetILGenerator().Emit(OpCodes.Ret);
        typeBuilder.DefineMethodOverride(methodBuilder, configureMethod);
    }

    private static void InvokeAddViewsFromAssembly(ProjectionBuilder builder, Type exampleType)
    {
        typeof(ProjectionBuilder).GetMethod(nameof(ProjectionBuilder.AddViewsFromAssembly))!
            .MakeGenericMethod(exampleType)
            .Invoke(builder, null);
    }

    private static void Compose(IServiceCollection services)
    {
        Compose(services, projection => projection
            .AddView<ProjectionViewA>());
    }

    private static void Compose(IServiceCollection services, Action<ProjectionBuilder> configureProjection)
    {
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(_ => { })
            .WithReadModel(read => read
                .UsingProjection(configureProjection)));
    }

    private static ServiceCollection CreateBuilderServices()
    {
        var services = new ServiceCollection();
        services.AddTransient<IViewContainerDefinition, TestContainerDefinition>();
        return services;
    }

    private static ServiceCollection CreateCompositionServices(
        bool registerNotificationService = true,
        bool registerViewContainer = true,
        bool registerLoggerFactory = true)
    {
        var services = new ServiceCollection();
        if (registerLoggerFactory) {
            services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
            services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        }

        if (registerNotificationService) {
            services.AddSingleton(Substitute.For<IViewNotificationService>());
        }

        if (registerViewContainer) {
            services.AddTransient<IViewContainerDefinition, TestContainerDefinition>();
        }

        services.AddSingleton(Substitute.For<IDistributedLockProvider>());
        services.AddSingleton(Substitute.For<IPartitionedContainer<TestContainerDefinition>>());
        services.AddSingleton(Substitute.For<ITableStore<SequenceStore<ProjectionViewA>.SequenceEntity>>());
        return services;
    }

    public class DynamicViewBase : IView
    {
        public Guid Id { get; set; }
        public Guid? ParentId { get; set; }
        public DateTimeOffset Created { get; set; }
        public DateTimeOffset Modified { get; set; }
        public IList<string> ClientPermissions { get; set; } = new List<string>();
    }

    public sealed class TestContainerDefinition : IViewContainerDefinition
    {
        public string Name => "test-container";
        public int TimeToLive => -1;
    }

    public sealed class OtherTestContainerDefinition : IViewContainerDefinition
    {
        public string Name => "other-test-container";
        public int TimeToLive => -1;
    }

    public sealed class TestEventStreamContainerDefinition : IEventStreamContainer
    {
        public string Name => "test-event-stream-container";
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
