using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.ReadModel.Views;
using FluentAssertions;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.ValueObjects;

public class ReadModelValueObjectTests
{
    [Fact]
    public void NotificationGroup_WhenCreatedFromValidString_PreservesValueAndId()
    {
        var id = Guid.NewGuid();

        var group = new NotificationGroup(id.ToString("n"));

        group.Value.Should().Be(id.ToString("n"));
        group.Id.Should().Be(id);
        string value = group;
        value.Should().Be(id.ToString("n"));
    }

    [Fact]
    public void NotificationGroup_WhenCreatedFromInvalidString_ThrowsArgumentException()
    {
        var act = () => new NotificationGroup("not-a-guid");

        act.Should().Throw<ArgumentException>().WithParameterName("value");
    }

    [Fact]
    public void NotificationGroup_WhenCreatedFromGuid_UsesCanonicalStringValue()
    {
        var id = Guid.NewGuid();

        var group = new NotificationGroup(id);

        group.Id.Should().Be(id);
        group.Value.Should().Be(id.ToString("n"));
    }

    [Fact]
    public void Partition_PreservesValueAndMapsToDeterministicNotificationGroup()
    {
        var partition = new Partition("orders/partition");

        partition.Value.Should().Be("orders/partition");
        partition.AsNotificationGroup().Should().Be(partition.AsNotificationGroup());
    }

    [Fact]
    public void ViewScope_WhenValueIsMissing_ThrowsArgumentException()
    {
        var act = () => new ViewScope(" ");

        act.Should().Throw<ArgumentException>().WithParameterName("value");
    }

    [Fact]
    public void ViewScope_PreservesValueAndMapsToNotificationGroup()
    {
        var scope = new ViewScope("orders");

        scope.Value.Should().Be("orders");
        scope.AsNotificationGroup().Id.Should().NotBeEmpty();
    }

    [Fact]
    public void Projection_PreservesEffectViewScopeAndDerivedNotificationGroup()
    {
        var view = new TestView { Id = Guid.NewGuid() };
        var scope = new ViewScope("orders");

        var projection = new Projection<TestView>(ProjectionEffect.Changed, view, scope);

        projection.Effect.Should().Be(ProjectionEffect.Changed);
        projection.View.Should().BeSameAs(view);
        projection.Scope.Should().BeSameAs(scope);
        projection.NotificationGroup.Should().Be(scope.AsNotificationGroup());
    }

    [Fact]
    public void SingleResult_ExposesResult()
    {
        var view = new TestView { Id = Guid.NewGuid() };

        var result = new SingleResult<TestView>(view);

        result.Result.Should().BeSameAs(view);
    }

    [Fact]
    public void IndexedStoragePage_WhenTotalCountIsNegative_ThrowsArgumentOutOfRangeException()
    {
        var act = () => new IndexedStoragePage<TestView>([], -1);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("totalCount");
    }

    [Fact]
    public void QueryConfigurationException_WithInnerException_PreservesBoth()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new QueryConfigurationException("configuration", inner);

        exception.Message.Should().Be("configuration");
        exception.InnerException.Should().BeSameAs(inner);
    }

    [Fact]
    public void ProjectionResult_ShouldChainUnlessFaultedOrReplay()
    {
        new ProjectionResult<TestView>(ProjectionOutcome.Success).ShouldChainToNextProjector.Should().BeTrue();
        new ProjectionResult<TestView>(ProjectionOutcome.Faulted).ShouldChainToNextProjector.Should().BeFalse();
        new ProjectionResult<TestView>(ProjectionOutcome.Replay).ShouldChainToNextProjector.Should().BeFalse();
    }

    [Fact]
    public void ProjectionResult_ToMessage_UsesFallbackForUnknownOutcome()
    {
        var result = new ProjectionResult<TestView>((ProjectionOutcome)999);

        result.ToMessage().Should().Be("Unexpected projection outcome (999).");
    }

    [Fact]
    public void PartitionFormatAttribute_GetFromView_WhenMissing_ThrowsInvalidOperationException()
    {
        var act = () => PartitionFormatAttribute.GetFromView<TestView>();

        act.Should().Throw<InvalidOperationException>()
            .WithMessage($"The view type {nameof(TestView)} did not have a {nameof(PartitionFormatAttribute)} defined.");
    }

    [Fact]
    public void ProjectionPropertySelection_WhenPropertyPathIsMissing_ThrowsArgumentException()
    {
        var act = () => new ProjectionPropertySelection(" ", Guid.NewGuid(), ProjectionRowOperation.Equal);

        act.Should().Throw<ArgumentException>().WithParameterName("propertyPath");
    }

    private class TestView : IView
    {
        public Guid Id { get; set; }
        public DateTimeOffset Created { get; set; }
        public DateTimeOffset Modified { get; set; }
        public IList<string> ClientPermissions { get; set; } = [];
        public Guid? ParentId { get; set; }
    }
}
