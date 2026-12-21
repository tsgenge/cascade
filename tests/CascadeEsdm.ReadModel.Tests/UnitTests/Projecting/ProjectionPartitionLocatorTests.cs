using AutoMapper;
using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Projecting.Configuration;
using CascadeEsdm.ReadModel.Views;
using FluentAssertions;
using NSubstitute;

namespace CascadeEsdm.ReadModel.UnitTests.UnitTests.Projecting;

public class ProjectionPartitionLocatorTests
{
    private static ProjectionPartitionLocator<TView> CreateSut<TView>(IMapper? mapper = null)
    {
        return new ProjectionPartitionLocator<TView>(mapper ?? Substitute.For<IMapper>());
    }

    private static EventEnvelope CreateEnvelope(
        IDomainEvent? domainEvent = null,
        AuthenticatedContext? securityContext = null)
    {
        return new EventEnvelope(
            new EventSource("TestAssembly/TestAggregate", Guid.NewGuid(), "TestCommand"),
            new Subject(Guid.NewGuid(), "TestAggregate"),
            securityContext ?? new AuthenticatedContext(
                new UserIdentity(Guid.NewGuid()),
                new Tenant(Guid.NewGuid())),
            ClientChannel.Empty,
            domainEvent ?? new TestPartitionEvent(Guid.NewGuid()),
            1);
    }

    private static IMapper CreateExplicitKeyMapper<TView>(EventEnvelope envelope, Guid key)
    {
        var mapper = Substitute.For<IMapper>();

        mapper.Map<ExplicitPartitionKey<TView>>(envelope,
                Arg.Any<Action<IMappingOperationOptions<object, ExplicitPartitionKey<TView>>>>())
            .Returns(_ => throw new AutoMapperMappingException("No envelope mapping"));

        mapper.Map<ExplicitPartitionKey<TView>>(envelope.Event,
                Arg.Any<Action<IMappingOperationOptions<object, ExplicitPartitionKey<TView>>>>())
            .Returns(new ExplicitPartitionKey<TView>(key));

        return mapper;
    }

    [Fact]
    public void GetPartition_WhenStaticPartition_AlwaysAppendsInvariantLowercaseViewTypeName()
    {
        var result = CreateSut<StaticPartitionView>().GetPartition(CreateEnvelope());

        result.Value.Should().Be("shared-staticpartitionview");
    }

    [Fact]
    public void GetPartition_WhenTwoViewsUseSameAuthoredPartition_ProducesViewSpecificPartitions()
    {
        var envelope = CreateEnvelope();

        var first = CreateSut<FirstCollisionView>().GetPartition(envelope);
        var second = CreateSut<SecondCollisionView>().GetPartition(envelope);

        first.Value.Should().Be("shared-firstcollisionview");
        second.Value.Should().Be("shared-secondcollisionview");
        first.Value.Should().NotBe(second.Value);
    }

    [Fact]
    public void GetPartition_WhenAuthoredPartitionAlreadyContainsViewName_StillAppendsViewTypeName()
    {
        var result = CreateSut<AlreadyQualifiedView>().GetPartition(CreateEnvelope());

        result.Value.Should().Be("orders-alreadyqualifiedview-alreadyqualifiedview");
    }

    [Fact]
    public void GetPartition_WhenExplicitPartitionToken_MapsKeyBeforeAppendingViewTypeName()
    {
        var key = Guid.NewGuid();
        var envelope = CreateEnvelope(new TestPartitionEvent(key));
        var mapper = CreateExplicitKeyMapper<ExplicitPartitionView>(envelope, key);

        var result = CreateSut<ExplicitPartitionView>(mapper).GetPartition(envelope);

        result.Value.Should().Be($"items-{key:n}-explicitpartitionview");
    }

    [Fact]
    public void GetPartition_WhenTenantToken_SubstitutesTenantBeforeAppendingViewTypeName()
    {
        var envelope = CreateEnvelope();

        var result = CreateSut<TenantPartitionView>().GetPartition(envelope);

        result.Value.Should().Be($"tenants-{envelope.SecurityContext.Tenant}-tenantpartitionview");
    }

    [Fact]
    public void GetPartition_WhenUserToken_SubstitutesUserBeforeAppendingViewTypeName()
    {
        var envelope = CreateEnvelope();

        var result = CreateSut<UserPartitionView>().GetPartition(envelope);

        result.Value.Should().Be($"users-{envelope.SecurityContext.User}-userpartitionview");
    }

    private sealed record TestPartitionEvent(Guid PartitionKey) : IDomainEvent;

    private abstract class ViewBase : IView
    {
        public Guid Id { get; set; }
        public DateTimeOffset Created { get; set; }
        public DateTimeOffset Modified { get; set; }
        public IList<string> ClientPermissions { get; set; } = new List<string>();
        public Guid? ParentId { get; set; }
    }

    [PartitionFormat("shared")]
    private sealed class StaticPartitionView : ViewBase;

    [PartitionFormat("shared")]
    private sealed class FirstCollisionView : ViewBase;

    [PartitionFormat("shared")]
    private sealed class SecondCollisionView : ViewBase;

    [PartitionFormat("orders-alreadyqualifiedview")]
    private sealed class AlreadyQualifiedView : ViewBase;

    [PartitionFormat("items-{partitionId}")]
    private sealed class ExplicitPartitionView : ViewBase;

    [PartitionFormat("tenants-{tenantId}")]
    private sealed class TenantPartitionView : ViewBase;

    [PartitionFormat("users-{userId}")]
    private sealed class UserPartitionView : ViewBase;
}
