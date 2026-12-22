using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.SharedKernel.Querying;

namespace CascadeEsdm.ReadModel.Querying;

public interface IPageResultFactory<TModel, TPageResult>
    where TPageResult : IPageResult<TModel>
{
    TPageResult CreateContinuousPage(IReadOnlyList<TModel> page, string? continuationToken,
        NotificationGroup? notificationGroup);

    TPageResult CreateIndexedPage(IReadOnlyList<TModel> page, int totalCount, int pageIndex, int pageSize,
        NotificationGroup? notificationGroup);
}

public interface ISingleResultFactory<TModel>
{
    ISingleResult<TModel> Create(TModel? result, NotificationGroup? notificationGroup);
}
