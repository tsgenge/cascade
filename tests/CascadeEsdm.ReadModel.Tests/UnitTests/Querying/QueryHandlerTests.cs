using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.SharedKernel.Querying;
using FluentAssertions;
using NSubstitute;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Querying;

public class QueryHandlerTests
{
    private readonly IModelNotificationGroupResolver<HandlerModel> _notificationGroupResolver =
        Substitute.For<IModelNotificationGroupResolver<HandlerModel>>();
    private readonly IModelScopeResolver<HandlerModel> _scopeResolver = Substitute.For<IModelScopeResolver<HandlerModel>>();
    private readonly IQueryStorage<HandlerModel> _storage = Substitute.For<IQueryStorage<HandlerModel>>();

    public QueryHandlerTests()
    {
        _scopeResolver.Resolve(Arg.Any<AuthenticatedContext>(), Arg.Any<Guid?>())
            .Returns(new ViewScope("handler-scope"));
        _notificationGroupResolver.Resolve(Arg.Any<ViewScope>())
            .Returns(ci => ((ViewScope)ci[0]).AsNotificationGroup());
        _storage.Capabilities.Returns(new QueryStorageCapabilities(true, true));
    }

    [Fact]
    public async Task GetPageAsync_WhenContinuous_PassesCompiledQueryScopeAndPageToStorage()
    {
        var template = new HandlerQueryConfiguration().Build();
        var filter = new ContinuousHandlerFilter { PageSize = 17, ContinuationToken = "incoming" };
        var rows = new[] { new HandlerModel { Id = Guid.NewGuid() } };
        CompiledQuery? capturedQuery = null;
        ViewScope? capturedScope = null;
        ContinuousQueryPageRequest? capturedRequest = null;
        _storage.GetContinuousPageAsync(Arg.Any<CompiledQuery>(), Arg.Any<ViewScope>(),
                Arg.Any<ContinuousQueryPageRequest>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                capturedQuery = (CompiledQuery)ci[0];
                capturedScope = (ViewScope)ci[1];
                capturedRequest = (ContinuousQueryPageRequest)ci[2];
                return new ContinuousStoragePage<HandlerModel>(rows, "next");
            });
        var sut = CreateSut(template);

        var result = await sut.GetPageAsync(filter);

        capturedQuery.Should().NotBeNull();
        capturedQuery!.KeyPropertyPath.Should().Be(nameof(HandlerModel.Id));
        capturedScope!.Value.Should().Be("handler-scope");
        capturedRequest.Should().Be(new ContinuousQueryPageRequest(17, "incoming"));
        capturedQuery.Scope.Should().Be(capturedScope);
        capturedQuery.Page.Should().Be(capturedRequest);
        result.Page.Should().BeEquivalentTo(rows);
        result.ContinuationToken.Value.Should().Be("next");
    }

    [Fact]
    public async Task GetPageAsync_WhenIndexed_PassesIndexedRequestAndReturnsCountMetadata()
    {
        var template = new IndexedHandlerQueryConfiguration().Build();
        var filter = new IndexedHandlerFilter { PageIndex = 2, PageSize = 25 };
        var rows = new[] { new HandlerModel { Id = Guid.NewGuid() } };
        CompiledQuery? capturedQuery = null;
        ViewScope? capturedScope = null;
        IndexedQueryPageRequest? capturedRequest = null;
        _storage.GetIndexedPageAsync(Arg.Any<CompiledQuery>(), Arg.Any<ViewScope>(),
                Arg.Any<IndexedQueryPageRequest>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
            {
                capturedQuery = (CompiledQuery)ci[0];
                capturedScope = (ViewScope)ci[1];
                capturedRequest = (IndexedQueryPageRequest)ci[2];
                return new IndexedStoragePage<HandlerModel>(rows, 123);
            });
        var sut = CreateIndexedSut(template);

        var result = await sut.GetPageAsync(filter);

        capturedQuery.Should().NotBeNull();
        capturedQuery!.Scope.Should().Be(capturedScope);
        capturedQuery.Page.Should().Be(capturedRequest);
        result.Page.Should().BeEquivalentTo(rows);
        result.TotalCount.Should().Be(123);
        result.PageIndex.Should().Be(2);
        result.PageSize.Should().Be(25);
    }

    [Fact]
    public async Task GetPageAsync_WhenContinuousUnsupported_ThrowsCapabilityExceptionBeforeExecution()
    {
        _storage.Capabilities.Returns(new QueryStorageCapabilities(false, true));
        var sut = CreateSut(new HandlerQueryConfiguration().Build());

        var act = () => sut.GetPageAsync(new ContinuousHandlerFilter());

        await act.Should().ThrowAsync<QueryCapabilityException>().WithMessage("*does not support continuous paging*");
        await _storage.DidNotReceive().GetContinuousPageAsync(Arg.Any<CompiledQuery>(), Arg.Any<ViewScope>(),
            Arg.Any<ContinuousQueryPageRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetPageAsync_WhenIndexedUnsupported_ThrowsCapabilityExceptionBeforeExecution()
    {
        _storage.Capabilities.Returns(new QueryStorageCapabilities(true, false));
        var sut = CreateIndexedSut(new IndexedHandlerQueryConfiguration().Build());

        var act = () => sut.GetPageAsync(new IndexedHandlerFilter());

        await act.Should().ThrowAsync<QueryCapabilityException>().WithMessage("*does not support indexed paging*");
        await _storage.DidNotReceive().GetIndexedPageAsync(Arg.Any<CompiledQuery>(), Arg.Any<ViewScope>(),
            Arg.Any<IndexedQueryPageRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetSingleAsync_WhenHit_ReturnsResultAndNotificationGroup()
    {
        var id = Guid.NewGuid();
        var model = new HandlerModel { Id = id };
        _storage.GetSingleAsync(Arg.Any<CompiledQuery>(), id, Arg.Any<ViewScope>(), Arg.Any<CancellationToken>())
            .Returns(model);
        var sut = CreateSut(new HandlerQueryConfiguration().Build(), notifications: true);

        var result = await sut.GetSingleAsync(new HandlerSingleQuery(id));

        result.Result.Should().BeSameAs(model);
        result.Should().BeOfType<NotifyingSingleResult<HandlerModel>>()
            .Which.NotificationGroup.Should().Be(new ViewScope("handler-scope").AsNotificationGroup());
    }

    [Fact]
    public async Task GetSingleAsync_WhenMiss_ReturnsNullPayloadButRetainsNotificationGroup()
    {
        var id = Guid.NewGuid();
        _storage.GetSingleAsync(Arg.Any<CompiledQuery>(), id, Arg.Any<ViewScope>(), Arg.Any<CancellationToken>())
            .Returns((HandlerModel?)null);
        var sut = CreateSut(new HandlerQueryConfiguration().Build(), notifications: true);

        var result = await sut.GetSingleAsync(new HandlerSingleQuery(id));

        result.Result.Should().BeNull();
        result.Should().BeOfType<NotifyingSingleResult<HandlerModel>>()
            .Which.NotificationGroup.Should().Be(new ViewScope("handler-scope").AsNotificationGroup());
    }

    [Fact]
    public async Task GetSingleAsync_WhenNotificationsDisabled_ReturnsPlainResult()
    {
        var id = Guid.NewGuid();
        _storage.GetSingleAsync(Arg.Any<CompiledQuery>(), id, Arg.Any<ViewScope>(), Arg.Any<CancellationToken>())
            .Returns((HandlerModel?)null);
        var sut = CreateSut(new HandlerQueryConfiguration().Build());

        var result = await sut.GetSingleAsync(new HandlerSingleQuery(id));

        result.Should().BeOfType<SingleResult<HandlerModel>>();
        result.Should().NotBeAssignableTo<INotifyingResult>();
    }

    [Fact]
    public async Task GetSingleAsync_UsesLogicalKeyAndExactlyOneResolvedScope()
    {
        var id = Guid.NewGuid();
        var parentId = Guid.NewGuid();
        var query = new HandlerSingleQuery(id) { ParentId = parentId };
        _storage.GetSingleAsync(Arg.Any<CompiledQuery>(), id, Arg.Any<ViewScope>(), Arg.Any<CancellationToken>())
            .Returns((HandlerModel?)null);
        var sut = CreateSut(new HandlerQueryConfiguration().Build());

        await sut.GetSingleAsync(query);

        _scopeResolver.Received(1).Resolve(query.SecurityContext, parentId);
        await _storage.Received(1).GetSingleAsync(
            Arg.Is<CompiledQuery>(q => q.KeyPropertyPath == nameof(HandlerModel.Id) &&
                                       q.Scope != null && q.Scope.Value == "handler-scope" && q.Page == null),
            id,
            Arg.Is<ViewScope>(s => s.Value == "handler-scope"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetSingleAsync_WhenStorageFails_PropagatesFailureRatherThanMiss()
    {
        var expected = new InvalidOperationException("storage unavailable");
        _storage.GetSingleAsync(Arg.Any<CompiledQuery>(), Arg.Any<Guid>(), Arg.Any<ViewScope>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<HandlerModel?>(expected));
        var sut = CreateSut(new HandlerQueryConfiguration().Build());

        var act = () => sut.GetSingleAsync(new HandlerSingleQuery(Guid.NewGuid()));

        var failure = await act.Should().ThrowAsync<InvalidOperationException>();
        failure.Which.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task GetPageAsync_WhenStorageFails_PropagatesFailureRatherThanEmptyPage()
    {
        var expected = new InvalidOperationException("storage unavailable");
        _storage.GetContinuousPageAsync(Arg.Any<CompiledQuery>(), Arg.Any<ViewScope>(),
                Arg.Any<ContinuousQueryPageRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<ContinuousStoragePage<HandlerModel>>(expected));
        var sut = CreateSut(new HandlerQueryConfiguration().Build());

        var act = () => sut.GetPageAsync(new ContinuousHandlerFilter());

        var failure = await act.Should().ThrowAsync<InvalidOperationException>();
        failure.Which.Should().BeSameAs(expected);
    }

    [Fact]
    public async Task GetPageAsync_WhenFilterHasBothPagingShapes_ThrowsValidationBeforeExecution()
    {
        var template = new DualPagingHandlerQueryConfiguration().Build();
        var sut = new QueryHandler<HandlerModel, DualPagingFilter, HandlerSingleQuery, HandlerModel, PageResult<HandlerModel>>(
            template,
            _storage,
            new IdentityQueryModelTranslator<HandlerModel>(),
            _scopeResolver,
            _notificationGroupResolver,
            new DefaultPageResultFactory<HandlerModel, PageResult<HandlerModel>>(),
            new DefaultSingleResultFactory<HandlerModel>(),
            false);

        var act = () => sut.GetPageAsync(new DualPagingFilter());

        await act.Should().ThrowAsync<QueryValidationException>().WithMessage("*exactly one*");
        await _storage.DidNotReceive().GetContinuousPageAsync(Arg.Any<CompiledQuery>(), Arg.Any<ViewScope>(),
            Arg.Any<ContinuousQueryPageRequest>(), Arg.Any<CancellationToken>());
    }

    private QueryHandler<HandlerModel, ContinuousHandlerFilter, HandlerSingleQuery, HandlerModel, PageResult<HandlerModel>> CreateSut(
        CompiledQueryTemplate<HandlerModel, ContinuousHandlerFilter> template, bool notifications = false)
    {
        return new QueryHandler<HandlerModel, ContinuousHandlerFilter, HandlerSingleQuery, HandlerModel, PageResult<HandlerModel>>(
            template,
            _storage,
            new IdentityQueryModelTranslator<HandlerModel>(),
            _scopeResolver,
            _notificationGroupResolver,
            new DefaultPageResultFactory<HandlerModel, PageResult<HandlerModel>>(),
            new DefaultSingleResultFactory<HandlerModel>(),
            notifications);
    }

    private QueryHandler<HandlerModel, IndexedHandlerFilter, HandlerSingleQuery, HandlerModel, IndexedPageResult<HandlerModel>> CreateIndexedSut(
        CompiledQueryTemplate<HandlerModel, IndexedHandlerFilter> template)
    {
        return new QueryHandler<HandlerModel, IndexedHandlerFilter, HandlerSingleQuery, HandlerModel, IndexedPageResult<HandlerModel>>(
            template,
            _storage,
            new IdentityQueryModelTranslator<HandlerModel>(),
            _scopeResolver,
            _notificationGroupResolver,
            new DefaultPageResultFactory<HandlerModel, IndexedPageResult<HandlerModel>>(),
            new DefaultSingleResultFactory<HandlerModel>(),
            false);
    }

    public class HandlerModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class ContinuousHandlerFilter : IContinuousPageFilter
    {
        public AuthenticatedContext SecurityContext { get; set; } = new(new UserIdentity(Guid.NewGuid()), new Tenant(Guid.NewGuid()));
        public Guid? ParentId { get; set; }
        public int PageSize { get; set; } = 20;
        public string? ContinuationToken { get; set; }
        public string? Name { get; set; }
    }

    public class IndexedHandlerFilter : IIndexedPageFilter
    {
        public AuthenticatedContext SecurityContext { get; set; } = new(new UserIdentity(Guid.NewGuid()), new Tenant(Guid.NewGuid()));
        public Guid? ParentId { get; set; }
        public int PageIndex { get; set; }
        public int PageSize { get; set; } = 20;
        public string? Name { get; set; }
    }

    public class DualPagingFilter : IContinuousPageFilter, IIndexedPageFilter
    {
        public AuthenticatedContext SecurityContext { get; set; } = new(new UserIdentity(Guid.NewGuid()), new Tenant(Guid.NewGuid()));
        public Guid? ParentId { get; set; }
        public int PageSize { get; set; } = 20;
        public string? ContinuationToken { get; set; }
        public int PageIndex { get; set; }
    }

    public class HandlerSingleQuery : ISingleQuery
    {
        public HandlerSingleQuery(Guid id)
        {
            Id = id;
        }

        public Guid Id { get; }
        public AuthenticatedContext SecurityContext { get; set; } = new(new UserIdentity(Guid.NewGuid()), new Tenant(Guid.NewGuid()));
        public Guid? ParentId { get; set; }
    }

    private class HandlerQueryConfiguration : QueryConfiguration<HandlerModel, ContinuousHandlerFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<HandlerModel, ContinuousHandlerFilter> query)
        {
            query.Key(x => x.Id)
                .Filter(x => x.Name).EqualTo(x => x.Name);
        }
    }

    private class IndexedHandlerQueryConfiguration : QueryConfiguration<HandlerModel, IndexedHandlerFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<HandlerModel, IndexedHandlerFilter> query)
        {
            query.Key(x => x.Id)
                .Filter(x => x.Name).EqualTo(x => x.Name);
        }
    }

    private class DualPagingHandlerQueryConfiguration : QueryConfiguration<HandlerModel, DualPagingFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<HandlerModel, DualPagingFilter> query)
        {
            query.Key(x => x.Id);
        }
    }
}
