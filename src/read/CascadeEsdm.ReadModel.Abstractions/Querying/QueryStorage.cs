using CascadeEsdm.ReadModel.ValueObjects;

namespace CascadeEsdm.ReadModel.Querying;

public sealed record QueryStorageCapabilities
{
    public QueryStorageCapabilities(bool continuousPaging, bool indexedPaging)
    {
        ContinuousPaging = continuousPaging;
        IndexedPaging = indexedPaging;
    }

    public bool ContinuousPaging { get; }
    public bool IndexedPaging { get; }
}

public sealed record ContinuousStoragePage<TStorageModel>
{
    public ContinuousStoragePage(IReadOnlyList<TStorageModel> items, string? continuationToken)
    {
        Items = items ?? throw new ArgumentNullException(nameof(items));
        ContinuationToken = continuationToken;
    }

    public IReadOnlyList<TStorageModel> Items { get; }
    public string? ContinuationToken { get; }
}

public sealed record IndexedStoragePage<TStorageModel>
{
    public IndexedStoragePage(IReadOnlyList<TStorageModel> items, int totalCount)
    {
        if (totalCount < 0)
            throw new ArgumentOutOfRangeException(nameof(totalCount), "Total count must be zero or positive.");

        Items = items ?? throw new ArgumentNullException(nameof(items));
        TotalCount = totalCount;
    }

    public IReadOnlyList<TStorageModel> Items { get; }
    public int TotalCount { get; }
}

public interface IQueryStorage<TStorageModel>
{
    QueryStorageCapabilities Capabilities { get; }

    Task<TStorageModel?> GetSingleAsync(CompiledQuery query, Guid key, ViewScope scope,
        CancellationToken token = default);

    Task<ContinuousStoragePage<TStorageModel>> GetContinuousPageAsync(CompiledQuery query, ViewScope scope,
        ContinuousQueryPageRequest page, CancellationToken token = default);

    Task<IndexedStoragePage<TStorageModel>> GetIndexedPageAsync(CompiledQuery query, ViewScope scope,
        IndexedQueryPageRequest page, CancellationToken token = default);
}

public interface IQueryModelTranslator<in TStorageModel, out TModel>
{
    TModel Translate(TStorageModel storageModel);
}
