namespace CascadeEsdm.ReadModel.Querying;

public abstract class QueryConfiguration<TModel, TFilter>
{
    public CompiledQueryTemplate<TModel, TFilter> Build()
    {
        var builder = new QueryConfigurationBuilder<TModel, TFilter>();
        Configure(builder);
        return builder.Build();
    }

    protected abstract void Configure(QueryConfigurationBuilder<TModel, TFilter> query);
}

public sealed class CompiledQueryTemplate<TModel, TFilter>
{
    private readonly IReadOnlyList<CompiledFilterMapping<TFilter>> _mappings;

    internal CompiledQueryTemplate(string keyPropertyPath, IReadOnlyList<CompiledFilterMapping<TFilter>> mappings,
        IReadOnlyList<QuerySortField> ordering)
    {
        KeyPropertyPath = keyPropertyPath;
        _mappings = mappings;
        Ordering = ordering;
    }

    public string KeyPropertyPath { get; }
    public IReadOnlyList<QuerySortField> Ordering { get; }

    public CompiledQuery CompileSingle()
    {
        return new CompiledQuery(typeof(TModel), KeyPropertyPath, null, GetEffectiveOrdering());
    }

    public CompiledQuery Compile(TFilter filter)
    {
        if (filter == null)
            throw new ArgumentNullException(nameof(filter));

        var predicates = new List<QueryPredicate>();
        foreach (var mapping in _mappings) {
            var value = mapping.GetValue(filter);
            if (value == null)
                continue;

            if (value is IEmptyQueryRange emptyRange && emptyRange.IsEmpty)
                continue;

            var comparisons = mapping.TargetPropertyPaths
                .Select(target => (QueryPredicate)new QueryComparison(target, mapping.Operator, value, value.GetType()))
                .ToArray();

            if (comparisons.Length == 1)
                predicates.Add(comparisons[0]);
            else if (comparisons.Length > 1)
                predicates.Add(new OrQueryPredicate(comparisons));
        }

        QueryPredicate? predicate = predicates.Count switch
        {
            0 => null,
            1 => predicates[0],
            _ => new AndQueryPredicate(predicates)
        };

        return new CompiledQuery(typeof(TModel), KeyPropertyPath, predicate, GetEffectiveOrdering());
    }

    private IReadOnlyList<QuerySortField> GetEffectiveOrdering()
    {
        if (Ordering.Any(o => string.Equals(o.PropertyPath, KeyPropertyPath, StringComparison.Ordinal)))
            return Ordering;

        return Ordering.Concat(new[] { new QuerySortField(KeyPropertyPath, QuerySortDirection.Ascending, typeof(Guid)) }).ToArray();
    }
}

public sealed class CompiledFilterMapping<TFilter>
{
    internal CompiledFilterMapping(string filterPropertyPath, Func<TFilter, object?> getValue,
        QueryPredicateOperator operation, IReadOnlyList<string> targetPropertyPaths)
    {
        FilterPropertyPath = filterPropertyPath;
        GetValue = getValue;
        Operator = operation;
        TargetPropertyPaths = targetPropertyPaths;
    }

    public string FilterPropertyPath { get; }
    public Func<TFilter, object?> GetValue { get; }
    public QueryPredicateOperator Operator { get; }
    public IReadOnlyList<string> TargetPropertyPaths { get; }
}

public interface IEmptyQueryRange
{
    bool IsEmpty { get; }
}
