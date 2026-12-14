using CascadeEsdm.ReadModel.Composition;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Tests.UnitTests.Projecting;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Composition;

public class ViewBuilderTests
{
    [Fact]
    public void AddView_WhenFirstViewRegistered_AddsViewAndProjectionStore()
    {
        var services = new ServiceCollection();
        var builder = new ViewBuilder(services);

        builder.AddView<ProjectionViewA, TestContainerDefinition>();

        builder.Views.Should().ContainSingle().Which.Should().Be(typeof(ProjectionViewA));
        services.Count(descriptor => descriptor.ServiceType == typeof(IViewProjectionStore<ProjectionViewA>))
            .Should().Be(1);
    }

    [Fact]
    public void AddView_WhenSameViewRegisteredAgain_DoesNotDuplicateViewOrProjectionStore()
    {
        var services = new ServiceCollection();
        var builder = new ViewBuilder(services);

        builder.AddView<ProjectionViewA, TestContainerDefinition>();
        builder.AddView<ProjectionViewA, TestContainerDefinition>();

        builder.Views.Should().ContainSingle();
        services.Count(descriptor => descriptor.ServiceType == typeof(IViewProjectionStore<ProjectionViewA>))
            .Should().Be(1);
    }

    private sealed class TestContainerDefinition : IDocumentContainerDefinition
    {
        public string Name => "test-container";
        public int TimeToLive => -1;
    }
}
