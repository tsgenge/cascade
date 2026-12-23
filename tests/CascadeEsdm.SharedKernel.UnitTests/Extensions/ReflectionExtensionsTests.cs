using FluentAssertions;
using System.Reflection;

namespace CascadeEsdm.SharedKernel.UnitTests.Extensions;

public class ReflectionExtensionsTests
{
    [Fact]
    public void IsAssignableToGenericType_ReturnsTrueForDirectlyImplementedInterface()
    {
        typeof(DirectImplementation).IsAssignableToGenericType(typeof(IExampleGeneric<>)).Should().BeTrue();
    }

    [Fact]
    public void IsAssignableToGenericType_ReturnsTrueForMatchingOpenGenericType()
    {
        typeof(GenericImplementation<string>).IsAssignableToGenericType(typeof(GenericImplementation<>)).Should().BeTrue();
    }

    [Fact]
    public void IsAssignableToGenericType_ReturnsTrueForInheritedImplementation()
    {
        typeof(DerivedImplementation).IsAssignableToGenericType(typeof(IExampleGeneric<>)).Should().BeTrue();
    }

    [Fact]
    public void IsAssignableToGenericType_ReturnsFalseForUnrelatedType()
    {
        typeof(string).IsAssignableToGenericType(typeof(IExampleGeneric<>)).Should().BeFalse();
    }

    private interface IExampleGeneric<T> { }
    private sealed class DirectImplementation : IExampleGeneric<string> { }
    private class GenericImplementation<T> { }
    private class BaseImplementation<T> : IExampleGeneric<T> { }
    private sealed class DerivedImplementation : BaseImplementation<string> { }
}
