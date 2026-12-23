using AutoMapper;
using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Projecting.Configuration;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.ReadModel.Views;
using FluentAssertions;
using NSubstitute;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Projecting;

public class QueryProjectionScopeEqualityTests
{
    [Fact]
    public void ScopeAndNotificationGroup_WhenStaticPartition_AreEqualForProjectionAndQuery()
    {
        var context = CreateSecurityContext();
        var envelope = CreateEnvelope(context: context);

        var projectionScope = new ProjectionScopeResolver<StaticEqualityView>(Substitute.For<IMapper>()).GetScope(envelope);
        var queryScope = new ViewModelScopeResolver<StaticEqualityView>().Resolve(context, null);

        queryScope.Should().Be(projectionScope);
        queryScope.AsNotificationGroup().Should().Be(projectionScope.AsNotificationGroup());
        queryScope.Value.Should().Be("shared-staticequalityview");
        queryScope.AsNotificationGroup().Value.Should().Be("23ea46931e75bb04662f524e2a99a5e5");
    }

    [Fact]
    public void ScopeAndNotificationGroup_WhenExplicitPartition_AreEqualForProjectionAndQuery()
    {
        var key = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var context = CreateSecurityContext();
        var envelope = CreateEnvelope(context: context);
        var mapper = CreateExplicitKeyMapper<ExplicitEqualityView>(envelope, key);

        var projectionScope = new ProjectionScopeResolver<ExplicitEqualityView>(mapper).GetScope(envelope);
        var queryScope = new ViewModelScopeResolver<ExplicitEqualityView>().Resolve(context, key);

        queryScope.Should().Be(projectionScope);
        queryScope.AsNotificationGroup().Should().Be(projectionScope.AsNotificationGroup());
        queryScope.Value.Should().Be("items-aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa-explicitequalityview");
    }

    [Fact]
    public void ScopeAndNotificationGroup_WhenTenantAndUserTokens_AreEqualForProjectionAndQuery()
    {
        var context = CreateSecurityContext();
        var envelope = CreateEnvelope(context: context);

        var projectionScope = new ProjectionScopeResolver<TenantUserEqualityView>(Substitute.For<IMapper>()).GetScope(envelope);
        var queryScope = new ViewModelScopeResolver<TenantUserEqualityView>().Resolve(context, null);

        queryScope.Should().Be(projectionScope);
        queryScope.AsNotificationGroup().Should().Be(projectionScope.AsNotificationGroup());
    }

    [Fact]
    public void QueryScope_WhenExplicitPartitionViewOmitsParentId_FailsBeforeStorageExecution()
    {
        var act = () => new ViewModelScopeResolver<ExplicitEqualityView>().Resolve(CreateSecurityContext(), null);

        act.Should().Throw<QueryValidationException>().WithMessage("*must provide a parent id*");
    }

    private static AuthenticatedContext CreateSecurityContext()
    {
        return new AuthenticatedContext(
            new UserIdentity(Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc")),
            new Tenant(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb")));
    }

    private static EventEnvelope CreateEnvelope(IDomainEvent? domainEvent = null,
        AuthenticatedContext? context = null)
    {
        return new EventEnvelope(
            new EventSource("TestAssembly/TestAggregate", Guid.NewGuid(), "TestCommand"),
            new Subject(Guid.NewGuid(), "TestAggregate"),
            context ?? CreateSecurityContext(),
            ClientChannel.Empty,
            domainEvent ?? new EqualityEvent(),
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

    private sealed record EqualityEvent : IDomainEvent;

    private abstract class ViewBase : IView
    {
        public Guid Id { get; set; }
        public DateTimeOffset Created { get; set; }
        public DateTimeOffset Modified { get; set; }
        public IList<string> ClientPermissions { get; set; } = new List<string>();
        public Guid? ParentId { get; set; }
    }

    [PartitionFormat("shared")]
    private sealed class StaticEqualityView : ViewBase;

    [PartitionFormat("items-{partitionId}")]
    private sealed class ExplicitEqualityView : ViewBase;

    [PartitionFormat("tenants-{tenantId}-users-{userId}")]
    private sealed class TenantUserEqualityView : ViewBase;
}
