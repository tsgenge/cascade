using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.SharedKernel.Querying;

namespace CascadeEsdm.ReadModel.Querying;

internal sealed class QueryHandler<TModel, TFilter, TQuery, TStorageModel, TPageResult>
    : IQueryHandler<TModel, TFilter, TQuery, TPageResult>
    where TQuery : ISingleQuery
    where TPageResult : IPageResult<TModel>
{
    private readonly CompiledQueryTemplate<TModel, TFilter> _compiledQueryTemplate;
    private readonly bool _enrichNotifications;
    private readonly IModelNotificationGroupResolver<TModel>? _notificationGroupResolver;
    private readonly IPageResultFactory<TModel, TPageResult> _pageResultFactory;
    private readonly IModelScopeResolver<TModel> _scopeResolver;
    private readonly ISingleResultFactory<TModel> _singleResultFactory;
    private readonly IQueryStorage<TStorageModel> _storage;
    private readonly IQueryModelTranslator<TStorageModel, TModel> _translator;

    public QueryHandler(
        CompiledQueryTemplate<TModel, TFilter> compiledQueryTemplate,
        IQueryStorage<TStorageModel> storage,
        IQueryModelTranslator<TStorageModel, TModel> translator,
        IModelScopeResolver<TModel> scopeResolver,
        IModelNotificationGroupResolver<TModel>? notificationGroupResolver,
        IPageResultFactory<TModel, TPageResult> pageResultFactory,
        ISingleResultFactory<TModel> singleResultFactory,
        bool enrichNotifications)
    {
        _compiledQueryTemplate = compiledQueryTemplate ?? throw new ArgumentNullException(nameof(compiledQueryTemplate));
        _storage = storage ?? throw new ArgumentNullException(nameof(storage));
        _translator = translator ?? throw new ArgumentNullException(nameof(translator));
        _scopeResolver = scopeResolver ?? throw new ArgumentNullException(nameof(scopeResolver));
        _notificationGroupResolver = notificationGroupResolver;
        _pageResultFactory = pageResultFactory ?? throw new ArgumentNullException(nameof(pageResultFactory));
        _singleResultFactory = singleResultFactory ?? throw new ArgumentNullException(nameof(singleResultFactory));
        _enrichNotifications = enrichNotifications;
    }

    public async Task<TPageResult> GetPageAsync(TFilter filter, CancellationToken token = default)
    {
        if (filter == null)
            throw new ArgumentNullException(nameof(filter));

        var isContinuous = filter is IContinuousPageFilter;
        var isIndexed = filter is IIndexedPageFilter;
        if (isContinuous == isIndexed)
            throw new QueryValidationException(
                $"The filter {typeof(TFilter).Name} must implement exactly one of IContinuousPageFilter or IIndexedPageFilter.");

        var context = (IQueryContext)filter!;
        var scope = ResolveScope(context);
        var notificationGroup = ResolveNotificationGroup(scope);
        var compiledQuery = _compiledQueryTemplate.Compile(filter);

        if (isContinuous) {
            if (!_storage.Capabilities.ContinuousPaging)
                throw new QueryCapabilityException(
                    $"The storage adapter {_storage.GetType().Name} does not support continuous paging.");

            var pageFilter = (IContinuousPageFilter)filter!;
            var request = new ContinuousQueryPageRequest(pageFilter.PageSize, pageFilter.ContinuationToken);
            var page = await _storage.GetContinuousPageAsync(compiledQuery.WithExecutionContext(scope, request), scope, request, token);
            var items = page.Items.Select(item => _translator.Translate(item)).ToArray();
            return _pageResultFactory.CreateContinuousPage(items, page.ContinuationToken, notificationGroup);
        }

        if (!_storage.Capabilities.IndexedPaging)
            throw new QueryCapabilityException(
                $"The storage adapter {_storage.GetType().Name} does not support indexed paging.");

        var indexedFilter = (IIndexedPageFilter)filter!;
        var indexedRequest = new IndexedQueryPageRequest(indexedFilter.PageIndex, indexedFilter.PageSize);
        var indexedPage = await _storage.GetIndexedPageAsync(compiledQuery.WithExecutionContext(scope, indexedRequest), scope, indexedRequest, token);
        var indexedItems = indexedPage.Items.Select(item => _translator.Translate(item)).ToArray();
        return _pageResultFactory.CreateIndexedPage(indexedItems, indexedPage.TotalCount,
            indexedFilter.PageIndex, indexedFilter.PageSize, notificationGroup);
    }

    public async Task<ISingleResult<TModel>> GetSingleAsync(TQuery query, CancellationToken token = default)
    {
        if (query == null)
            throw new ArgumentNullException(nameof(query));

        var scope = ResolveScope(query);
        var notificationGroup = ResolveNotificationGroup(scope);
        var compiledQuery = _compiledQueryTemplate.CompileSingle();
        var stored = await _storage.GetSingleAsync(compiledQuery.WithExecutionContext(scope, null), query.Id, scope, token);
        var translated = stored == null ? default : _translator.Translate(stored);
        return _singleResultFactory.Create(translated, notificationGroup);
    }

    private ViewScope ResolveScope(IQueryContext context)
    {
        if (context.SecurityContext == null)
            throw new QueryValidationException($"The query {typeof(TQuery).Name} must carry a security context.");

        return _scopeResolver.Resolve(context.SecurityContext, context.ParentId);
    }

    private NotificationGroup? ResolveNotificationGroup(ViewScope scope)
    {
        if (!_enrichNotifications)
            return null;

        if (_notificationGroupResolver == null)
            throw new QueryConfigurationException(
                $"Notification enrichment for {typeof(TModel).Name} requires an IModelNotificationGroupResolver.");

        return _notificationGroupResolver.Resolve(scope);
    }
}

internal sealed class ViewQueryHandlerAdapter<TView, TFilter, TQuery, TPageResult>
    : IViewQueryHandler<TView, TFilter, TQuery, TPageResult>
    where TView : Views.IView
    where TQuery : ISingleQuery
    where TPageResult : IPageResult<TView>
{
    private readonly IQueryHandler<TView, TFilter, TQuery, TPageResult> _inner;

    public ViewQueryHandlerAdapter(IQueryHandler<TView, TFilter, TQuery, TPageResult> inner)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
    }

    public Task<TPageResult> GetPageAsync(TFilter filter, CancellationToken token = default)
    {
        return _inner.GetPageAsync(filter, token);
    }

    public Task<ISingleResult<TView>> GetSingleAsync(TQuery query, CancellationToken token = default)
    {
        return _inner.GetSingleAsync(query, token);
    }
}
