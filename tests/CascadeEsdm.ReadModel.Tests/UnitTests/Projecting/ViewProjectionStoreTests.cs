using AutoMapper;
using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Projecting.Configuration;
using CascadeEsdm.ReadModel.ValueObjects;
using FluentAssertions;
using NSubstitute;

namespace CascadeEsdm.ReadModel.UnitTests.UnitTests.Projecting;

public class ViewProjectionStoreTests
{
    private readonly IMapper _mapper = Substitute.For<IMapper>();
    private readonly IViewProjectionPersistence<TestView> _persistence = Substitute.For<IViewProjectionPersistence<TestView>>();
    private readonly IProjectionScopeResolver<TestView> _scopeResolver = Substitute.For<IProjectionScopeResolver<TestView>>();

    private ViewProjectionStore<TestView> CreateSut()
    {
        return new ViewProjectionStore<TestView>(_persistence, _mapper, _scopeResolver);
    }

    private static Subject CreateSubject()
    {
        return new Subject(Guid.NewGuid(), "TestAggregate");
    }

    private static EventEnvelope CreateEnvelope(Subject? subject = null)
    {
        return new EventEnvelope(
            new EventSource("TestAssembly/TestAggregate", Guid.NewGuid(), "TestCommand"),
            subject ?? CreateSubject(),
            new AuthenticatedContext(new UserIdentity(Guid.NewGuid()), new Tenant(Guid.NewGuid())),
            ClientChannel.Empty,
            new TestEvent(),
            1);
    }

    private static ViewScope DefaultScope()
    {
        return new ViewScope("test-scope");
    }

    private void SetupScope(EventEnvelope envelope, ViewScope? scope = null)
    {
        _scopeResolver.GetScope(envelope).Returns(scope ?? DefaultScope());
    }

    private void SetupRowLocator(RowLocator<TestView>? locator)
    {
        if (locator != null) {
            _mapper.Map<RowLocator<TestView>>(Arg.Any<IDomainEvent>(),
                    Arg.Any<Action<IMappingOperationOptions<object, RowLocator<TestView>>>>())
                .Returns(locator);
        }
        else {
            _mapper.Map<RowLocator<TestView>>(Arg.Any<IDomainEvent>(),
                    Arg.Any<Action<IMappingOperationOptions<object, RowLocator<TestView>>>>())
                .Returns(_ => throw new AutoMapperMappingException("No mapping"));
        }
    }

    [Fact]
    public void Constructor_WhenPersistenceIsNull_ThrowsArgumentNullException()
    {
        var act = () => new ViewProjectionStore<TestView>(null!, _mapper, _scopeResolver);
        act.Should().Throw<ArgumentNullException>().WithParameterName("persistence");
    }

    [Fact]
    public void Constructor_WhenMapperIsNull_ThrowsArgumentNullException()
    {
        var act = () => new ViewProjectionStore<TestView>(_persistence, null!, _scopeResolver);
        act.Should().Throw<ArgumentNullException>().WithParameterName("mapper");
    }

    [Fact]
    public void Constructor_WhenScopeResolverIsNull_ThrowsArgumentNullException()
    {
        var act = () => new ViewProjectionStore<TestView>(_persistence, _mapper, null!);
        act.Should().Throw<ArgumentNullException>().WithParameterName("scopeResolver");
    }

    [Fact]
    public async Task GetRowsAsync_WhenNoRowLocator_QueriesSourceSelectionInScope()
    {
        var subject = CreateSubject();
        var envelope = CreateEnvelope(subject);
        var scope = DefaultScope();
        SetupScope(envelope, scope);
        SetupRowLocator(null);
        _persistence.GetRowsAsync(Arg.Any<ProjectionRowQuery>()).Returns(Array.Empty<TestView>());

        await CreateSut().GetRowsAsync(envelope);

        await _persistence.Received(1).GetRowsAsync(Arg.Is<ProjectionRowQuery>(q =>
            q.Scope == scope &&
            q.ViewType == typeof(TestView) &&
            q.ViewName == nameof(TestView) &&
            q.Selection.GetType() == typeof(ProjectionSourceSelection) &&
            ((ProjectionSourceSelection)q.Selection).Subject == subject.Value));
    }

    [Fact]
    public async Task GetRowsAsync_WhenRowLocatorDefined_QueriesPropertySelection()
    {
        var envelope = CreateEnvelope();
        var locatorId = Guid.NewGuid();
        SetupScope(envelope);
        SetupRowLocator(new RowLocator<TestView>(
            new KeyValuePair<string, Guid>("Id", locatorId), ProjectionRowOperation.Equal));
        _persistence.GetRowsAsync(Arg.Any<ProjectionRowQuery>()).Returns(Array.Empty<TestView>());

        await CreateSut().GetRowsAsync(envelope);

        await _persistence.Received(1).GetRowsAsync(Arg.Is<ProjectionRowQuery>(q =>
            q.Selection.GetType() == typeof(ProjectionPropertySelection) &&
            ((ProjectionPropertySelection)q.Selection).PropertyPath == "Id" &&
            ((ProjectionPropertySelection)q.Selection).Value == locatorId &&
            ((ProjectionPropertySelection)q.Selection).Operation == ProjectionRowOperation.Equal));
    }

    [Fact]
    public async Task GetRowsAsync_ReturnsProviderRowsAndResolvedScope()
    {
        var envelope = CreateEnvelope();
        var scope = new ViewScope("expected-scope");
        var rows = new[] { new TestView { Id = Guid.NewGuid() } };
        SetupScope(envelope, scope);
        SetupRowLocator(null);
        _persistence.GetRowsAsync(Arg.Any<ProjectionRowQuery>()).Returns(rows);

        var result = await CreateSut().GetRowsAsync(envelope);

        result.Rows.Should().BeEquivalentTo(rows);
        result.Scope.Should().Be(scope);
    }

    [Fact]
    public async Task DeleteAsync_WhenNoRowLocator_ThrowsArgumentNullException()
    {
        var envelope = CreateEnvelope();
        SetupScope(envelope);
        SetupRowLocator(null);

        var act = () => CreateSut().DeleteAsync(envelope);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    public async Task DeleteAsync_ReturnsRemovedProjectionsWithResolvedScope()
    {
        var envelope = CreateEnvelope();
        var scope = DefaultScope();
        var row = new TestView { Id = Guid.NewGuid() };
        SetupScope(envelope, scope);
        SetupRowLocator(new RowLocator<TestView>(
            new KeyValuePair<string, Guid>("Id", row.Id), ProjectionRowOperation.Equal));
        _persistence.DeleteRowsAsync(Arg.Any<ProjectionRowQuery>()).Returns(new[] { row });

        var result = await CreateSut().DeleteAsync(envelope);

        result.Should().HaveCount(1);
        result[0].Effect.Should().Be(ProjectionEffect.Removed);
        result[0].View.Should().BeSameAs(row);
        result[0].Scope.Should().Be(scope);
    }

    [Fact]
    public async Task SaveAsync_PassesRowsAndWriteContextToProvider()
    {
        var subject = CreateSubject();
        var envelope = CreateEnvelope(subject);
        var scope = DefaultScope();
        var rows = new[] { new TestView { Id = Guid.NewGuid() } };
        SetupScope(envelope, scope);

        await CreateSut().SaveAsync(rows, envelope);

        await _persistence.Received(1).SaveRowsAsync(
            Arg.Is<IReadOnlyList<TestView>>(r => r.Count == 1 && ReferenceEquals(r[0], rows[0])),
            Arg.Is<ProjectionWriteContext>(c =>
                c.Scope == scope &&
                c.ViewType == typeof(TestView) &&
                c.ViewName == nameof(TestView) &&
                c.Subject == subject.Value));
    }
}
