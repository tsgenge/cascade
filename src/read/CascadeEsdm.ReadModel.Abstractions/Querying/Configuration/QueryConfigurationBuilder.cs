using System.Linq.Expressions;

namespace CascadeEsdm.ReadModel.Querying;

public sealed class QueryConfigurationBuilder<TModel, TFilter>
{
    private readonly List<CompiledFilterMapping<TFilter>> _mappings = new();
    private readonly HashSet<string> _filterProperties = new(StringComparer.Ordinal);
    private readonly List<QuerySortField> _ordering = new();
    private string? _keyPropertyPath;

    public QueryConfigurationBuilder<TModel, TFilter> Key(Expression<Func<TModel, Guid>> keySelector)
    {
        if (_keyPropertyPath != null)
            throw new QueryConfigurationException("A logical key mapping has already been configured.");

        _keyPropertyPath = QueryExpressionPath.GetPropertyPath(keySelector);
        return this;
    }

    public QueryFilterMappingBuilder<TModel, TFilter, TValue> Filter<TValue>(
        Expression<Func<TFilter, TValue>> filterSelector)
    {
        var filterPath = QueryExpressionPath.GetPropertyPath(filterSelector);
        if (!_filterProperties.Add(filterPath))
            throw new QueryConfigurationException($"The filter property '{filterPath}' has already been configured.");

        var compiled = filterSelector.Compile();
        Func<TFilter, object?> accessor = filter => compiled(filter);
        return new QueryFilterMappingBuilder<TModel, TFilter, TValue>(this, filterPath, accessor);
    }

    public QueryConfigurationBuilder<TModel, TFilter> OrderBy<TValue>(Expression<Func<TModel, TValue>> property)
    {
        return AddOrdering(property, QuerySortDirection.Ascending);
    }

    public QueryConfigurationBuilder<TModel, TFilter> OrderByDescending<TValue>(Expression<Func<TModel, TValue>> property)
    {
        return AddOrdering(property, QuerySortDirection.Descending);
    }

    public QueryConfigurationBuilder<TModel, TFilter> ThenBy<TValue>(Expression<Func<TModel, TValue>> property)
    {
        return AddOrdering(property, QuerySortDirection.Ascending);
    }

    public QueryConfigurationBuilder<TModel, TFilter> ThenByDescending<TValue>(Expression<Func<TModel, TValue>> property)
    {
        return AddOrdering(property, QuerySortDirection.Descending);
    }

    internal CompiledQueryTemplate<TModel, TFilter> Build()
    {
        if (_keyPropertyPath == null)
            throw new QueryConfigurationException($"A logical Guid key mapping is required for {typeof(TModel).Name}.");

        return new CompiledQueryTemplate<TModel, TFilter>(_keyPropertyPath, _mappings.ToArray(), _ordering.ToArray());
    }

    internal void AddMapping(string filterPropertyPath, Func<TFilter, object?> accessor,
        QueryPredicateOperator operation, IReadOnlyList<string> targetPropertyPaths)
    {
        _mappings.Add(new CompiledFilterMapping<TFilter>(filterPropertyPath, accessor, operation, targetPropertyPaths));
    }

    private QueryConfigurationBuilder<TModel, TFilter> AddOrdering<TValue>(
        Expression<Func<TModel, TValue>> property, QuerySortDirection direction)
    {
        var path = QueryExpressionPath.GetPropertyPath(property);
        if (_ordering.Any(o => string.Equals(o.PropertyPath, path, StringComparison.Ordinal)))
            throw new QueryConfigurationException($"The ordering property '{path}' has already been configured.");

        _ordering.Add(new QuerySortField(path, direction, typeof(TValue)));
        return this;
    }
}

public sealed class QueryFilterMappingBuilder<TModel, TFilter, TValue>
{
    private readonly QueryConfigurationBuilder<TModel, TFilter> _parent;
    private readonly string _filterPropertyPath;
    private readonly Func<TFilter, object?> _accessor;

    internal QueryFilterMappingBuilder(QueryConfigurationBuilder<TModel, TFilter> parent, string filterPropertyPath,
        Func<TFilter, object?> accessor)
    {
        _parent = parent;
        _filterPropertyPath = filterPropertyPath;
        _accessor = accessor;
    }

    public QueryConfigurationBuilder<TModel, TFilter> EqualTo<TModelValue>(
        Expression<Func<TModel, TModelValue>> modelProperty,
        params Expression<Func<TModel, TModelValue>>[] additionalModelProperties)
    {
        if (!AreCompatibleValues(typeof(TValue), typeof(TModelValue)))
            throw new QueryConfigurationException(
                $"The filter property '{_filterPropertyPath}' type {typeof(TValue).Name} is not compatible with the model property type {typeof(TModelValue).Name}.");

        return Add(QueryPredicateOperator.Equal, modelProperty, additionalModelProperties);
    }

    public QueryConfigurationBuilder<TModel, TFilter> StringContainsIn(
        Expression<Func<TModel, string>> modelProperty,
        params Expression<Func<TModel, string>>[] additionalModelProperties)
    {
        if (typeof(TValue) != typeof(string))
            throw new QueryConfigurationException($"The filter property '{_filterPropertyPath}' must be a string for string containment.");

        return Add(QueryPredicateOperator.StringContains, modelProperty, additionalModelProperties);
    }

    public QueryConfigurationBuilder<TModel, TFilter> ArrayContainsIn<TElement>(
        Expression<Func<TModel, IEnumerable<TElement>>> modelProperty,
        params Expression<Func<TModel, IEnumerable<TElement>>>[] additionalModelProperties)
    {
        if (!AreCompatibleValues(typeof(TValue), typeof(TElement)))
            throw new QueryConfigurationException(
                $"The filter property '{_filterPropertyPath}' type {typeof(TValue).Name} is not compatible with the collection element type {typeof(TElement).Name}.");

        return Add(QueryPredicateOperator.ArrayContains, modelProperty, additionalModelProperties);
    }

    public QueryConfigurationBuilder<TModel, TFilter> RangeOf<TBoundary>(
        Expression<Func<TModel, TBoundary>> modelProperty,
        params Expression<Func<TModel, TBoundary>>[] additionalModelProperties)
    {
        var expectedRangeType = typeof(QueryRange<TBoundary>);
        if (!expectedRangeType.IsAssignableFrom(typeof(TValue)))
            throw new QueryConfigurationException(
                $"The filter property '{_filterPropertyPath}' must be QueryRange<{typeof(TBoundary).Name}> for the configured range target.");

        return Add(QueryPredicateOperator.Range, modelProperty, additionalModelProperties);
    }

    public QueryConfigurationBuilder<TModel, TFilter> PatternIn(
        Expression<Func<TModel, string>> modelProperty,
        params Expression<Func<TModel, string>>[] additionalModelProperties)
    {
        if (typeof(TValue) != typeof(QueryPattern))
            throw new QueryConfigurationException($"The filter property '{_filterPropertyPath}' must be a QueryPattern.");

        return Add(QueryPredicateOperator.Pattern, modelProperty, additionalModelProperties);
    }

    private static bool AreCompatibleValues(Type filterType, Type modelType)
    {
        var effectiveFilterType = Nullable.GetUnderlyingType(filterType) ?? filterType;
        var effectiveModelType = Nullable.GetUnderlyingType(modelType) ?? modelType;
        return effectiveFilterType == effectiveModelType ||
               effectiveModelType.IsAssignableFrom(effectiveFilterType);
    }

    private QueryConfigurationBuilder<TModel, TFilter> Add<TExpression>(
        QueryPredicateOperator operation,
        Expression<TExpression> modelProperty,
        params Expression<TExpression>[] additionalModelProperties)
    {
        var paths = new[] { modelProperty }.Concat(additionalModelProperties)
            .Select(QueryExpressionPath.GetPropertyPath)
            .ToArray();

        if (paths.Distinct(StringComparer.Ordinal).Count() != paths.Length)
            throw new QueryConfigurationException($"The filter property '{_filterPropertyPath}' maps the same model property more than once.");

        _parent.AddMapping(_filterPropertyPath, _accessor, operation, paths);
        return _parent;
    }
}
