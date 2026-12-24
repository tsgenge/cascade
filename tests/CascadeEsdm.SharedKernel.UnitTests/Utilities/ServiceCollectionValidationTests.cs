using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.SharedKernel.UnitTests.Utilities;

public class ServiceCollectionValidationTests
{
    [Fact]
    public void AddGeneric_RejectsClosedInterfaceType()
    {
        var services = new ServiceCollection();

        var act = () => services.AddGeneric(typeof(IExampleInterface<string>), typeof(BaseImplementation<>));

        act.Should().Throw<ArgumentException>().WithParameterName("interfaceType");
    }

    [Fact]
    public void AddGeneric_RejectsClosedImplementationType()
    {
        var services = new ServiceCollection();

        var act = () => services.AddGeneric(typeof(IExampleInterface<>), typeof(BaseImplementation<string>));

        act.Should().Throw<ArgumentException>().WithParameterName("implementationType");
    }

    [Fact]
    public void AddScopedGeneric_RegistersImplementationWithScopedLifetime()
    {
        var services = new ServiceCollection();

        services.AddScopedGeneric(typeof(IExampleInterface<>), typeof(BaseImplementation<>));

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IExampleInterface<>) &&
            d.ImplementationType == typeof(BaseImplementation<>) &&
            d.Lifetime == ServiceLifetime.Scoped);
    }

    [Fact]
    public void AddTransientGeneric_RegistersImplementationWithTransientLifetime()
    {
        var services = new ServiceCollection();

        services.AddTransientGeneric(typeof(IExampleInterface<>), typeof(BaseImplementation<>));

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IExampleInterface<>) &&
            d.ImplementationType == typeof(BaseImplementation<>) &&
            d.Lifetime == ServiceLifetime.Transient);
    }

    [Fact]
    public void AddGenericDecorator_RejectsClosedInterfaceType()
    {
        var services = new ServiceCollection();

        var act = () => services.AddGenericDecorator(typeof(IExampleInterface<string>), typeof(DecoratorImplementation1<>));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AddGenericDecorator_RejectsClosedDecoratorType()
    {
        var services = new ServiceCollection();

        var act = () => services.AddGenericDecorator(typeof(IExampleInterface<>), typeof(DecoratorImplementation1<string>));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AddGenericDecorator_WithoutClosedImplementation_ThrowsMeaningfulError()
    {
        var services = new ServiceCollection();

        var act = () => services.AddGenericDecorator(typeof(IExampleInterface<>), typeof(DecoratorImplementation1<>));

        act.Should().Throw<ArgumentException>()
            .WithMessage("The interface does not have an existing closed-type implementation registered*");
    }

    [Fact]
    public void AddGenericDecorator_WithImplementationInstance_UsesExistingInstanceAsInnerService()
    {
        var inner = new BaseImplementation<ExampleType1>();
        var services = new ServiceCollection();
        services.AddSingleton<IExampleInterface<ExampleType1>>(inner);

        services.AddGenericDecorator(typeof(IExampleInterface<>), typeof(DecoratorImplementation1<>));

        using var provider = services.BuildServiceProvider();
        var implementation = provider.GetRequiredService<IExampleInterface<ExampleType1>>();
        implementation.Should().BeOfType<DecoratorImplementation1<ExampleType1>>();
        var callOrder = new List<string>();
        implementation.DoIt(new ExampleType1(), callOrder);
        callOrder.Should().Equal("DecoratorImplementation1`1", "BaseImplementation`1");
    }
}
