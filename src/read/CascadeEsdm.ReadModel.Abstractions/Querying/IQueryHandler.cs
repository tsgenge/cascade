using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SharedKernel.Querying;

namespace CascadeEsdm.ReadModel.Querying;

public interface IQueryHandler<TModel, in TFilter, in TQuery, TPageResult>
    where TQuery : ISingleQuery
    where TPageResult : IPageResult<TModel>
{
    Task<TPageResult> GetPageAsync(TFilter filter, CancellationToken token = default);
    Task<ISingleResult<TModel>> GetSingleAsync(TQuery query, CancellationToken token = default);
}

public interface IViewQueryHandler<TView, in TFilter, in TQuery, TPageResult>
    : IQueryHandler<TView, TFilter, TQuery, TPageResult>
    where TView : IView
    where TQuery : ISingleQuery
    where TPageResult : IPageResult<TView> { }
