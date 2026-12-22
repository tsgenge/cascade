using CascadeEsdm.Contracts.Security;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SharedKernel.Querying;

namespace CascadeEsdm.ReadModel.Querying;

internal sealed class IdentityQueryModelTranslator<TModel> : IQueryModelTranslator<TModel, TModel>
{
    public TModel Translate(TModel storageModel)
    {
        return storageModel;
    }
}

internal sealed class DefaultNotificationGroupResolver<TModel> : IModelNotificationGroupResolver<TModel>
{
    public NotificationGroup Resolve(ViewScope scope)
    {
        return scope.AsNotificationGroup();
    }
}

internal sealed class StaticModelScopeResolver<TModel> : IModelScopeResolver<TModel>
{
    public ViewScope Resolve(AuthenticatedContext securityContext, Guid? parentId)
    {
        return new ViewScope(typeof(TModel).Name.ToLowerInvariant());
    }
}

internal sealed class ViewModelScopeResolver<TView> : ViewPartitionLocator<TView>, IModelScopeResolver<TView>
    where TView : IView
{
    public ViewScope Resolve(AuthenticatedContext securityContext, Guid? parentId)
    {
        return GetScope(securityContext, () =>
        {
            if (!parentId.HasValue)
                throw new QueryValidationException(
                    $"The query for view {typeof(TView).Name} must provide a parent id to resolve its logical scope.");

            return parentId.Value.ToString("n");
        });
    }
}

internal sealed class DefaultPageResultFactory<TModel, TPageResult> : IPageResultFactory<TModel, TPageResult>
    where TPageResult : IPageResult<TModel>
{
    public TPageResult CreateContinuousPage(IReadOnlyList<TModel> page, string? continuationToken,
        NotificationGroup? notificationGroup)
    {
        object result;
        if (notificationGroup != null)
            result = new NotifyingPageResult<TModel>(page, new PageContinuationToken(continuationToken), notificationGroup);
        else
            result = new PageResult<TModel>(page, new PageContinuationToken(continuationToken));

        if (result is not TPageResult typed)
            throw new QueryConfigurationException(
                $"The default page result factory cannot create {typeof(TPageResult).Name}. Register a custom IPageResultFactory.");

        return typed;
    }

    public TPageResult CreateIndexedPage(IReadOnlyList<TModel> page, int totalCount, int pageIndex, int pageSize,
        NotificationGroup? notificationGroup)
    {
        object result;
        if (notificationGroup != null)
            result = new NotifyingIndexedPageResult<TModel>(page, totalCount, pageIndex, pageSize, notificationGroup);
        else
            result = new IndexedPageResult<TModel>(page, totalCount, pageIndex, pageSize);

        if (result is not TPageResult typed)
            throw new QueryConfigurationException(
                $"The default page result factory cannot create {typeof(TPageResult).Name}. Register a custom IPageResultFactory.");

        return typed;
    }
}

internal sealed class DefaultSingleResultFactory<TModel> : ISingleResultFactory<TModel>
{
    public ISingleResult<TModel> Create(TModel? result, NotificationGroup? notificationGroup)
    {
        return notificationGroup == null
            ? new SingleResult<TModel>(result)
            : new NotifyingSingleResult<TModel>(result, notificationGroup);
    }
}
