using CascadeEsdm.ReadModel.ValueObjects;

namespace CascadeEsdm.ReadModel.Querying;

public enum QueryPredicateOperator
{
    Equal,
    StringContains,
    ArrayContains,
    Range,
    Pattern
}

public abstract record QueryPredicate;

public sealed record QueryComparison : QueryPredicate
{
    public QueryComparison(string propertyPath, QueryPredicateOperator operation, object? value, Type valueType)
    {
        if (value == null)
            throw new QueryValidationException("A query comparison value is required; null filter values must be omitted before compilation.");
        if (operation == QueryPredicateOperator.StringContains && value is string text && text.Length == 0)
            throw new QueryValidationException("String containment requires a non-empty value.");

        PropertyPath = propertyPath ?? throw new ArgumentNullException(nameof(propertyPath));
        Operator = operation;
        Value = value;
        ValueType = valueType ?? throw new ArgumentNullException(nameof(valueType));
    }

    public string PropertyPath { get; }
    public QueryPredicateOperator Operator { get; }
    public object? Value { get; }
    public Type ValueType { get; }
}

public sealed record AndQueryPredicate : QueryPredicate
{
    public AndQueryPredicate(IReadOnlyList<QueryPredicate> predicates)
    {
        Predicates = predicates ?? throw new ArgumentNullException(nameof(predicates));
    }

    public IReadOnlyList<QueryPredicate> Predicates { get; }
}

public sealed record OrQueryPredicate : QueryPredicate
{
    public OrQueryPredicate(IReadOnlyList<QueryPredicate> predicates)
    {
        Predicates = predicates ?? throw new ArgumentNullException(nameof(predicates));
    }

    public IReadOnlyList<QueryPredicate> Predicates { get; }
}

public enum QuerySortDirection
{
    Ascending,
    Descending
}

public sealed record QuerySortField
{
    public QuerySortField(string propertyPath, QuerySortDirection direction, Type? propertyType = null)
    {
        PropertyPath = propertyPath ?? throw new ArgumentNullException(nameof(propertyPath));
        Direction = direction;
        PropertyType = propertyType;
    }

    public string PropertyPath { get; }
    public QuerySortDirection Direction { get; }
    public Type? PropertyType { get; }
}

public sealed record CompiledQuery
{
    public CompiledQuery(Type modelType, string keyPropertyPath, QueryPredicate? predicate,
        IReadOnlyList<QuerySortField> ordering, ViewScope? scope = null, QueryPageRequest? page = null)
    {
        ModelType = modelType ?? throw new ArgumentNullException(nameof(modelType));
        KeyPropertyPath = keyPropertyPath ?? throw new ArgumentNullException(nameof(keyPropertyPath));
        Predicate = predicate;
        Ordering = ordering ?? throw new ArgumentNullException(nameof(ordering));
        Scope = scope;
        Page = page;
    }

    public Type ModelType { get; }
    public string KeyPropertyPath { get; }
    public QueryPredicate? Predicate { get; }
    public IReadOnlyList<QuerySortField> Ordering { get; }
    public ViewScope? Scope { get; }
    public QueryPageRequest? Page { get; }

    public CompiledQuery WithExecutionContext(ViewScope scope, QueryPageRequest? page)
    {
        if (scope == null)
            throw new ArgumentNullException(nameof(scope));

        return new CompiledQuery(ModelType, KeyPropertyPath, Predicate, Ordering, scope, page);
    }
}

public abstract record QueryPageRequest
{
    protected QueryPageRequest(int pageSize)
    {
        if (pageSize <= 0)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be positive.");

        PageSize = pageSize;
    }

    public int PageSize { get; }
}

public sealed record ContinuousQueryPageRequest : QueryPageRequest
{
    public ContinuousQueryPageRequest(int pageSize, string? continuationToken)
        : base(pageSize)
    {
        ContinuationToken = continuationToken;
    }

    public string? ContinuationToken { get; }
}

public sealed record IndexedQueryPageRequest : QueryPageRequest
{
    public IndexedQueryPageRequest(int pageIndex, int pageSize)
        : base(pageSize)
    {
        if (pageIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(pageIndex), "Page index must be zero or positive.");

        PageIndex = pageIndex;
    }

    public int PageIndex { get; }
}
