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

public class ProjectionScopeResolverTests
{
    private static ProjectionScopeResolver<TView> CreateSut<TView>(IMapper? mapper = null)
    {
        return new ProjectionScopeResolver<TView>(mapper ?? Substitute.For<IMapper>());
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
    public void GetScope_WhenStaticPartition_AlwaysAppendsInvariantLowercaseViewTypeName()
    {
        var result = CreateSut<StaticPartitionView>().GetScope(CreateEnvelope());

        result.Value.Should().Be("shared-staticpartitionview");
    }

    [Fact]
    public void GetScope_WhenTwoViewsUseSameAuthoredPartition_ProducesViewSpecificPartitions()
    {
        var envelope = CreateEnvelope();

        var first = CreateSut<FirstCollisionView>().GetScope(envelope);
        var second = CreateSut<SecondCollisionView>().GetScope(envelope);

        first.Value.Should().Be("shared-firstcollisionview");
        second.Value.Should().Be("shared-secondcollisionview");
        first.Value.Should().NotBe(second.Value);
    }

    [Fact]
    public void GetScope_WhenAuthoredPartitionAlreadyContainsViewName_StillAppendsViewTypeName()
    {
        var result = CreateSut<AlreadyQualifiedView>().GetScope(CreateEnvelope());

        result.Value.Should().Be("orders-alreadyqualifiedview-alreadyqualifiedview");
    }

    [Fact]
    public void GetScope_WhenExplicitPartitionToken_MapsKeyBeforeAppendingViewTypeName()
    {
        var key = Guid.NewGuid();
        var envelope = CreateEnvelope(new TestPartitionEvent(key));
        var mapper = CreateExplicitKeyMapper<ExplicitPartitionView>(envelope, key);

        var result = CreateSut<ExplicitPartitionView>(mapper).GetScope(envelope);

        result.Value.Should().Be($"items-{key:n}-explicitpartitionview");
    }

    [Fact]
    public void GetScope_WhenTenantToken_SubstitutesTenantBeforeAppendingViewTypeName()
    {
        var envelope = CreateEnvelope();

        var result = CreateSut<TenantPartitionView>().GetScope(envelope);

        result.Value.Should().Be($"tenants-{envelope.SecurityContext.Tenant}-tenantpartitionview");
    }

    [Fact]
    public void GetScope_WhenUserToken_SubstitutesUserBeforeAppendingViewTypeName()
    {
        var envelope = CreateEnvelope();

        var result = CreateSut<UserPartitionView>().GetScope(envelope);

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
