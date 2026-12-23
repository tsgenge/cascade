using System.Text.Json;
using System.Text.RegularExpressions;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;

namespace CascadeEsdm.Storage.CosmosDb;

internal sealed class CosmosParameterisedQuery
{
    private readonly List<CosmosQueryValue> _parameters = [];

    public CosmosParameterisedQuery(string text, IEnumerable<CosmosQueryValue> parameters)
    {
        Text = text;
        _parameters.AddRange(parameters);
    }

    public string Text { get; }
    public IReadOnlyList<CosmosQueryValue> Parameters => _parameters;
}

internal sealed record CosmosQueryValue
{
    public CosmosQueryValue(string name, object? value)
    {
        Name = name;
        Value = value;
    }

    public string Name { get; }
    public object? Value { get; }
}

internal static class CosmosQueryTranslator
{
    private static readonly Regex PathSegmentPattern = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

    public static CosmosParameterisedQuery CreateSingle(CompiledQuery query, Guid key, ViewScope scope)
    {
        var parameters = CreateBaseParameters(query, scope);
        parameters.Add(new CosmosQueryValue("@__key", key.ToString()));
        var keyPath = string.Equals(query.KeyPropertyPath, "Id", StringComparison.Ordinal)
            ? "c.id"
            : CreateViewPath(query.KeyPropertyPath);
        var sql = $"SELECT * FROM c WHERE {CreateBaseWhere()} AND {keyPath} = @__key";
        return new CosmosParameterisedQuery(sql, parameters);
    }

    public static CosmosParameterisedQuery CreateContinuousPage(CompiledQuery query, ViewScope scope)
    {
        var parameters = CreateBaseParameters(query, scope);
        var where = CreateWhere(query.Predicate, parameters);
        var sql = $"SELECT * FROM c WHERE {where} ORDER BY {CreateOrdering(query)}";
        return new CosmosParameterisedQuery(sql, parameters);
    }

    public static string CreateBaseWhere()
    {
        return "c.type = @__type AND c.partitionKey = @__scope";
    }

    public static string CreateWhere(QueryPredicate? predicate, List<CosmosQueryValue> parameters)
    {
        var baseWhere = CreateBaseWhere();
        if (predicate == null)
            return baseWhere;

        return $"{baseWhere} AND ({TranslatePredicate(predicate, parameters)})";
    }

    public static string TranslateProjectionSelection(ProjectionRowSelection selection,
        List<CosmosQueryValue> parameters)
    {
        if (selection is ProjectionSourceSelection sourceSelection) {
            var parameter = AddParameter(parameters, sourceSelection.Subject, "subject");
            return $"ARRAY_CONTAINS(c.sources, {parameter})";
        }

        if (selection is not ProjectionPropertySelection propertySelection)
            throw new QueryValidationException($"Unsupported projection row selection {selection.GetType().Name}.");

        var path = CreateViewPath(propertySelection.PropertyPath);
        return propertySelection.Operation switch
        {
            ProjectionRowOperation.Equal =>
                $"{path} = {AddParameter(parameters, propertySelection.Value.ToString(), "selectValue")}",
            ProjectionRowOperation.StringContains =>
                $"CONTAINS({path}, {AddParameter(parameters, propertySelection.Value.ToString(), "selectValue")}, true)",
            ProjectionRowOperation.ArrayContains =>
                $"ARRAY_CONTAINS({path}, {AddParameter(parameters, propertySelection.Value.ToString(), "selectValue")})",
            _ => throw new QueryValidationException($"Unsupported projection row operation {propertySelection.Operation}.")
        };
    }

    private static List<CosmosQueryValue> CreateBaseParameters(CompiledQuery query, ViewScope scope)
    {
        return
        [
            new CosmosQueryValue("@__type", query.ModelType.Name),
            new CosmosQueryValue("@__scope", scope.Value)
        ];
    }

    private static string TranslatePredicate(QueryPredicate predicate, List<CosmosQueryValue> parameters)
    {
        return predicate switch
        {
            AndQueryPredicate and => string.Join(" AND ",
                and.Predicates.Select(p => $"({TranslatePredicate(p, parameters)})")),
            OrQueryPredicate or => string.Join(" OR ",
                or.Predicates.Select(p => $"({TranslatePredicate(p, parameters)})")),
            QueryComparison comparison => TranslateComparison(comparison, parameters),
            _ => throw new QueryValidationException($"Unsupported query predicate {predicate.GetType().Name}.")
        };
    }

    private static string TranslateComparison(QueryComparison comparison, List<CosmosQueryValue> parameters)
    {
        var path = CreateViewPath(comparison.PropertyPath);
        return comparison.Operator switch
        {
            QueryPredicateOperator.Equal => TranslateEquality(comparison, path, parameters),
            QueryPredicateOperator.StringContains => TranslateStringContains(comparison, path, parameters),
            QueryPredicateOperator.ArrayContains => TranslateArrayContains(comparison, path, parameters),
            QueryPredicateOperator.Range => TranslateRange(comparison, path, parameters),
            QueryPredicateOperator.Pattern => TranslatePattern(comparison, path, parameters),
            _ => throw new QueryValidationException($"Unsupported query operator {comparison.Operator}.")
        };
    }

    private static string TranslateEquality(QueryComparison comparison, string path,
        List<CosmosQueryValue> parameters)
    {
        var valueType = Nullable.GetUnderlyingType(comparison.ValueType) ?? comparison.ValueType;
        if (!IsSupportedScalarType(valueType))
            throw new QueryValidationException($"The value type {comparison.ValueType.Name} is not supported by Cosmos query translation.");

        return $"{path} = {AddParameter(parameters, comparison.Value, "value")}";
    }

    private static string TranslateArrayContains(QueryComparison comparison, string path,
        List<CosmosQueryValue> parameters)
    {
        var valueType = Nullable.GetUnderlyingType(comparison.ValueType) ?? comparison.ValueType;
        if (!IsSupportedScalarType(valueType))
            throw new QueryValidationException($"The array element type {comparison.ValueType.Name} is not supported by Cosmos query translation.");

        return $"ARRAY_CONTAINS({path}, {AddParameter(parameters, comparison.Value, "value")})";
    }

    private static string TranslateStringContains(QueryComparison comparison, string path,
        List<CosmosQueryValue> parameters)
    {
        if ((Nullable.GetUnderlyingType(comparison.ValueType) ?? comparison.ValueType) != typeof(string))
            throw new QueryValidationException("String containment requires a string filter value.");

        return $"CONTAINS({path}, {AddParameter(parameters, comparison.Value, "value")}, true)";
    }

    private static string TranslateRange(QueryComparison comparison, string path, List<CosmosQueryValue> parameters)
    {
        if (comparison.Value == null)
            throw new QueryValidationException("A range comparison requires a range value.");

        var rangeType = comparison.ValueType;
        if (!rangeType.IsGenericType || rangeType.GetGenericTypeDefinition() != typeof(QueryRange<>))
            throw new QueryValidationException("A range comparison requires a QueryRange<T> value.");

        var boundaryType = Nullable.GetUnderlyingType(rangeType.GetGenericArguments()[0]) ?? rangeType.GetGenericArguments()[0];
        if (!IsSupportedRangeBoundaryType(boundaryType))
            throw new QueryValidationException($"The range boundary type {boundaryType.Name} is not supported by Cosmos query translation.");

        var predicates = new List<string>();
        if ((bool)rangeType.GetProperty(nameof(QueryRange<int>.HasLower))!.GetValue(comparison.Value)!) {
            var lower = rangeType.GetProperty(nameof(QueryRange<int>.Lower))!.GetValue(comparison.Value);
            predicates.Add($"{path} >= {AddParameter(parameters, lower, "lower")}");
        }

        if ((bool)rangeType.GetProperty(nameof(QueryRange<int>.HasUpper))!.GetValue(comparison.Value)!) {
            var upper = rangeType.GetProperty(nameof(QueryRange<int>.Upper))!.GetValue(comparison.Value);
            predicates.Add($"{path} <= {AddParameter(parameters, upper, "upper")}");
        }

        if (predicates.Count == 0)
            throw new QueryValidationException("An open range must be omitted before provider translation.");

        return string.Join(" AND ", predicates.Select(p => $"({p})"));
    }

    private static string TranslatePattern(QueryComparison comparison, string path,
        List<CosmosQueryValue> parameters)
    {
        if (comparison.Value is not QueryPattern pattern)
            throw new QueryValidationException("A pattern comparison requires a QueryPattern value.");

        var modifiers = pattern.CaseSensitive ? "" : "i";
        return $"RegexMatch({path}, {AddParameter(parameters, pattern.Value, "pattern")}, \"{modifiers}\")";
    }

    private static bool IsSupportedScalarType(Type type)
    {
        return type == typeof(string) || type == typeof(bool) || type == typeof(Guid) ||
               IsSupportedRangeBoundaryType(type);
    }

    private static bool IsSupportedRangeBoundaryType(Type type)
    {
        return type == typeof(byte) || type == typeof(short) || type == typeof(int) || type == typeof(long) ||
               type == typeof(float) || type == typeof(double) || type == typeof(decimal);
    }

    private static string CreateOrdering(CompiledQuery query)
    {
        if (query.Ordering.Count == 0)
            throw new QueryValidationException("Compiled queries must carry deterministic key ordering.");

        return string.Join(", ", query.Ordering.Select(order =>
            $"{CreateViewPath(order.PropertyPath)} {(order.Direction == QuerySortDirection.Descending ? "DESC" : "ASC")}"));
    }

    private static string CreateViewPath(string propertyPath)
    {
        if (string.IsNullOrWhiteSpace(propertyPath))
            throw new QueryValidationException("A query property path is required.");

        var segments = propertyPath.Split('.');
        if (segments.Any(segment => !PathSegmentPattern.IsMatch(segment)))
            throw new QueryValidationException($"The query property path '{propertyPath}' is not a supported Cosmos document path.");

        return "c.view." + string.Join(".", segments.Select(ToCamelCase));
    }

    private static string ToCamelCase(string segment)
    {
        return JsonNamingPolicy.CamelCase.ConvertName(segment);
    }

    private static string AddParameter(List<CosmosQueryValue> parameters, object? value, string prefix)
    {
        var name = $"@__{prefix}{parameters.Count}";
        parameters.Add(new CosmosQueryValue(name, NormaliseParameterValue(value)));
        return name;
    }

    private static object? NormaliseParameterValue(object? value)
    {
        if (value is decimal decimalValue)
            ValidateDecimalValue(decimalValue);

        if (value is Enum enumValue)
            return Convert.ChangeType(enumValue, Enum.GetUnderlyingType(enumValue.GetType()));

        return value;
    }

    private static void ValidateDecimalValue(decimal value)
    {
        var fractionalDigits = (decimal.GetBits(value)[3] >> 16) & 0x7f;
        if (fractionalDigits > 10 || CountIntegerDigits(value) + fractionalDigits > 15)
            throw new QueryValidationException(
                "Cosmos decimal querying supports at most 15 total integer and fractional digits, with at most 10 fractional digits.");
    }

    private static int CountIntegerDigits(decimal value)
    {
        var integer = decimal.Truncate(value < 0 ? -value : value);
        var digits = 0;
        while (integer >= 1m) {
            integer = decimal.Floor(integer / 10m);
            digits++;
        }

        return digits;
    }
}
