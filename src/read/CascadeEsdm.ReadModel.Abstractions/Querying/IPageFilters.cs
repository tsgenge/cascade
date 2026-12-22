namespace CascadeEsdm.ReadModel.Querying;

public interface IContinuousPageFilter : IQueryContext
{
    int PageSize { get; }
    string? ContinuationToken { get; }
}

public interface IIndexedPageFilter : IQueryContext
{
    int PageIndex { get; }
    int PageSize { get; }
}
