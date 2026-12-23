using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;

namespace CascadeEsdm.OtherTestDomain.Reading.Monsters;

public sealed class MonsterStorageTranslator : IQueryModelTranslator<MonsterStorageRow, MonsterListItem>
{
    public MonsterListItem Translate(MonsterStorageRow storageModel)
    {
        return new MonsterListItem
        {
            Id = storageModel.Id,
            Name = storageModel.Title,
            Scariness = storageModel.Scariness,
            Tags = storageModel.Tags.ToArray()
        };
    }
}

public sealed class MonsterNotificationGroupResolver : IModelNotificationGroupResolver<MonsterListItem>
{
    public NotificationGroup Resolve(ViewScope scope)
    {
        return scope.AsNotificationGroup();
    }
}

public sealed class InMemoryMonsterQueryStorage : IQueryStorage<MonsterStorageRow>
{
    private readonly List<MonsterStorageRow> _rows;

    public InMemoryMonsterQueryStorage(IEnumerable<MonsterStorageRow> rows)
    {
        _rows = rows.ToList();
    }

    public CompiledQuery? LastCompiledQuery { get; private set; }
    public ViewScope? LastScope { get; private set; }
    public QueryStorageCapabilities Capabilities { get; } = new(true, false);

    public Task<MonsterStorageRow?> GetSingleAsync(CompiledQuery query, Guid key, ViewScope scope,
        CancellationToken token = default)
    {
        Capture(query, scope);
        return Task.FromResult(_rows.SingleOrDefault(row => row.Id == key));
    }

    public Task<ContinuousStoragePage<MonsterStorageRow>> GetContinuousPageAsync(CompiledQuery query, ViewScope scope,
        ContinuousQueryPageRequest page, CancellationToken token = default)
    {
        Capture(query, scope);
        var offset = 0;
        if (!string.IsNullOrWhiteSpace(page.ContinuationToken) &&
            (!int.TryParse(page.ContinuationToken, out offset) || offset < 0))
            throw new QueryValidationException("The supplied continuation token is not valid for this storage adapter.");

        var filtered = _rows.Where(row => Matches(query.Predicate, row)).ToArray();
        var items = filtered.Skip(offset).Take(page.PageSize).ToArray();
        var nextOffset = offset + items.Length;
        var continuation = nextOffset < filtered.Length ? nextOffset.ToString() : null;
        return Task.FromResult(new ContinuousStoragePage<MonsterStorageRow>(items, continuation));
    }

    public Task<IndexedStoragePage<MonsterStorageRow>> GetIndexedPageAsync(CompiledQuery query, ViewScope scope,
        IndexedQueryPageRequest page, CancellationToken token = default)
    {
        throw new QueryCapabilityException("The monster storage adapter does not support indexed paging.");
    }

    private void Capture(CompiledQuery query, ViewScope scope)
    {
        LastCompiledQuery = query;
        LastScope = scope;
    }

    private static bool Matches(QueryPredicate? predicate, MonsterStorageRow row)
    {
        return predicate switch
        {
            null => true,
            AndQueryPredicate and => and.Predicates.All(p => Matches(p, row)),
            OrQueryPredicate or => or.Predicates.Any(p => Matches(p, row)),
            QueryComparison comparison => Matches(comparison, row),
            _ => throw new QueryValidationException($"Unsupported query predicate {predicate.GetType().Name}.")
        };
    }

    private static bool Matches(QueryComparison comparison, MonsterStorageRow row)
    {
        return comparison switch
        {
            _ when comparison.PropertyPath == nameof(MonsterListItem.Name) &&
                   comparison.Operator == QueryPredicateOperator.StringContains =>
                row.Title.Contains((string)comparison.Value!, StringComparison.OrdinalIgnoreCase),
            _ when comparison.PropertyPath == nameof(MonsterListItem.Scariness) &&
                   comparison.Operator == QueryPredicateOperator.Equal =>
                row.Scariness.Equals(comparison.Value),
            _ => throw new QueryValidationException($"The monster adapter does not support {comparison.PropertyPath} {comparison.Operator}.")
        };
    }
}
