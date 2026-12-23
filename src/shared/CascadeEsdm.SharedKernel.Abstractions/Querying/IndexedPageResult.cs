namespace CascadeEsdm.SharedKernel.Querying;

public record IndexedPageResult<TModel> : IIndexedPageResult<TModel>
{
    public IndexedPageResult(IReadOnlyList<TModel> page, int totalCount, int pageIndex, int pageSize)
    {
        if (pageSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be positive.");
        if (pageIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(pageIndex), "Page index must be zero or positive.");
        if (totalCount < 0)
            throw new ArgumentOutOfRangeException(nameof(totalCount), "Total count must be zero or positive.");

        Page = page ?? throw new ArgumentNullException(nameof(page));
        TotalCount = totalCount;
        PageIndex = pageIndex;
        PageSize = pageSize;
        PageCount = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
    }

    public IReadOnlyList<TModel> Page { get; }
    public int TotalCount { get; }
    public int PageCount { get; }
    public int PageIndex { get; }
    public int PageSize { get; }
}
