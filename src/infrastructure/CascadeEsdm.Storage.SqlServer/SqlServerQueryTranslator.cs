using System.Data;
using System.Text.Json;
using System.Text.RegularExpressions;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;

namespace CascadeEsdm.Storage.SqlServer;

internal sealed class ParameterisedSql
{
    private readonly List<SqlQueryParameter> _parameters = [];

    public ParameterisedSql(string text, IEnumerable<SqlQueryParameter> parameters)
    {
        Text = text;
        _parameters.AddRange(parameters);
    }

    public string Text { get; }
    public IReadOnlyList<SqlQueryParameter> Parameters => _parameters;
}

internal sealed record SqlQueryParameter
{
    public SqlQueryParameter(string name, object? value, SqlDbType? dbType = null, byte? precision = null,
        byte? scale = null)
    {
        Name = name;
        Value = value;
        DbType = dbType;
        Precision = precision;
        Scale = scale;
    }

    public string Name { get; }
    public object? Value { get; }
    public SqlDbType? DbType { get; }
    public byte? Precision { get; }
    public byte? Scale { get; }
}

internal static class SqlServerModelNames
{
    public static string GetModelTypeName(Type modelType)
    {
        return modelType.FullName ?? modelType.Name;
    }
}

internal static class SqlServerQueryTranslator
{
    private const string CaseSensitiveCollation = "Latin1_General_100_BIN2";
    private const string CaseInsensitiveCollation = "Latin1_General_100_CI_AI";
    private static readonly Regex PathSegmentPattern = new("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

    public static ParameterisedSql CreateSingle(CompiledQuery query, Guid key, ViewScope scope)
    {
        var parameters = CreateBaseParameters(query, scope);
        parameters.Add(new SqlQueryParameter("@__key", key));
        var keyPredicate = string.Equals(query.KeyPropertyPath, "Id", StringComparison.Ordinal)
            ? "[RowKey] = @__key"
            : $"{CreateTypedExtraction(ValidateJsonPath(query.KeyPropertyPath), typeof(Guid))} = @__key";
        var sql = $"SELECT [Payload] FROM {SqlServerSchemaInitializer.QualifiedTableName} " +
                  $"WHERE {CreateBaseWhere()} AND {keyPredicate}";
        return new ParameterisedSql(sql, parameters);
    }

    public static ParameterisedSql CreateIndexedPage(CompiledQuery query, ViewScope scope,
        IndexedQueryPageRequest page, out ParameterisedSql countQuery)
    {
        var parameters = CreateBaseParameters(query, scope);
        var where = CreateWhere(query.Predicate, parameters);
        countQuery = new ParameterisedSql(
            $"SELECT COUNT_BIG(1) FROM {SqlServerSchemaInitializer.QualifiedTableName} WHERE {where}",
            parameters.Select(p => new SqlQueryParameter(p.Name, p.Value, p.DbType, p.Precision, p.Scale)));

        var offsetParameter = AddParameter(parameters, (long)page.PageIndex * page.PageSize, "offset");
        var pageSizeParameter = AddParameter(parameters, page.PageSize, "pageSize");
        var sql = $"SELECT [Payload] FROM {SqlServerSchemaInitializer.QualifiedTableName} WHERE {where} " +
                  $"ORDER BY {CreateOrdering(query)} OFFSET {offsetParameter} ROWS FETCH NEXT {pageSizeParameter} ROWS ONLY";
        return new ParameterisedSql(sql, parameters);
    }

    public static string CreateBaseWhere()
    {
        return "[ModelType] = @__modelType AND [Scope] = @__scope";
    }

    public static string CreateWhere(QueryPredicate? predicate, List<SqlQueryParameter> parameters)
    {
        var baseWhere = CreateBaseWhere();
        if (predicate == null)
            return baseWhere;

        return $"{baseWhere} AND ({TranslatePredicate(predicate, parameters)})";
    }

    public static string TranslateProjectionSelection(CascadeEsdm.ReadModel.Projecting.ProjectionRowSelection selection,
        List<SqlQueryParameter> parameters)
    {
        if (selection is CascadeEsdm.ReadModel.Projecting.ProjectionSourceSelection sourceSelection) {
            var parameter = AddParameter(parameters, sourceSelection.Subject, "subject");
            return $"EXISTS (SELECT 1 FROM OPENJSON([Sources]) WHERE [value] = {parameter})";
        }

        if (selection is not CascadeEsdm.ReadModel.Projecting.ProjectionPropertySelection propertySelection)
            throw new QueryValidationException($"Unsupported projection row selection {selection.GetType().Name}.");

        var path = ValidateJsonPath(propertySelection.PropertyPath);
        return propertySelection.Operation switch
        {
            CascadeEsdm.ReadModel.Projecting.ProjectionRowOperation.Equal =>
                $"{CreateTypedExtraction(path, typeof(Guid))} = {AddParameter(parameters, propertySelection.Value, "selectValue")}",
            CascadeEsdm.ReadModel.Projecting.ProjectionRowOperation.StringContains =>
                $"CHARINDEX({AddParameter(parameters, propertySelection.Value.ToString(), "selectValue")} COLLATE {CaseInsensitiveCollation}, " +
                $"COALESCE(JSON_VALUE([Payload], N'{path}'), N'') COLLATE {CaseInsensitiveCollation}) > 0",
            CascadeEsdm.ReadModel.Projecting.ProjectionRowOperation.ArrayContains =>
                $"EXISTS (SELECT 1 FROM OPENJSON([Payload], N'{path}') WHERE TRY_CONVERT(uniqueidentifier, [value]) = {AddParameter(parameters, propertySelection.Value, "selectValue")})",
            _ => throw new QueryValidationException($"Unsupported projection row operation {propertySelection.Operation}.")
        };
    }

    private static List<SqlQueryParameter> CreateBaseParameters(CompiledQuery query, ViewScope scope)
    {
        return
        [
            new SqlQueryParameter("@__modelType", SqlServerModelNames.GetModelTypeName(query.ModelType)),
            new SqlQueryParameter("@__scope", scope.Value)
        ];
    }

    private static string TranslatePredicate(QueryPredicate predicate, List<SqlQueryParameter> parameters)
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

    private static string TranslateComparison(QueryComparison comparison, List<SqlQueryParameter> parameters)
    {
        var path = ValidateJsonPath(comparison.PropertyPath);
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

    private static string TranslateEquality(QueryComparison comparison, string path, List<SqlQueryParameter> parameters)
    {
        var parameter = AddParameter(parameters, comparison.Value, "value");
        var valueType = GetEffectiveType(comparison.ValueType);
        if (valueType == typeof(string))
            return $"JSON_VALUE([Payload], N'{path}') COLLATE {CaseSensitiveCollation} = {parameter}";

        if (!IsSupportedScalarType(valueType))
            throw new QueryValidationException($"The value type {comparison.ValueType.Name} is not supported by SQL Server query translation.");

        return $"{CreateTypedExtraction(path, valueType)} = {parameter}";
    }

    private static string TranslateStringContains(QueryComparison comparison, string path,
        List<SqlQueryParameter> parameters)
    {
        if (GetEffectiveType(comparison.ValueType) != typeof(string))
            throw new QueryValidationException("String containment requires a string filter value.");

        var parameter = AddParameter(parameters, comparison.Value, "value");
        return $"CHARINDEX({parameter} COLLATE {CaseInsensitiveCollation}, " +
               $"COALESCE(JSON_VALUE([Payload], N'{path}'), N'') COLLATE {CaseInsensitiveCollation}) > 0";
    }

    private static string TranslateArrayContains(QueryComparison comparison, string path,
        List<SqlQueryParameter> parameters)
    {
        var parameter = AddParameter(parameters, comparison.Value, "value");
        var valueType = GetEffectiveType(comparison.ValueType);
        if (valueType == typeof(string)) {
            return $"EXISTS (SELECT 1 FROM OPENJSON([Payload], N'{path}') " +
                   $"WHERE [value] COLLATE {CaseSensitiveCollation} = {parameter})";
        }

        if (!IsSupportedScalarType(valueType))
            throw new QueryValidationException($"The array element type {comparison.ValueType.Name} is not supported by SQL Server query translation.");

        return $"EXISTS (SELECT 1 FROM OPENJSON([Payload], N'{path}') " +
               $"WHERE TRY_CONVERT({GetSqlType(valueType)}, [value]) = {parameter})";
    }

    private static string TranslateRange(QueryComparison comparison, string path, List<SqlQueryParameter> parameters)
    {
        if (comparison.Value == null)
            throw new QueryValidationException("A range comparison requires a range value.");

        var rangeType = comparison.ValueType;
        if (!rangeType.IsGenericType || rangeType.GetGenericTypeDefinition() != typeof(QueryRange<>))
            throw new QueryValidationException("A range comparison requires a QueryRange<T> value.");

        var boundaryType = GetEffectiveType(rangeType.GetGenericArguments()[0]);
        if (!IsSupportedRangeBoundaryType(boundaryType))
            throw new QueryValidationException($"The range boundary type {boundaryType.Name} is not supported by SQL Server query translation.");

        var extraction = CreateTypedExtraction(path, boundaryType);
        var predicates = new List<string>();
        if ((bool)rangeType.GetProperty(nameof(QueryRange<int>.HasLower))!.GetValue(comparison.Value)!) {
            var lower = rangeType.GetProperty(nameof(QueryRange<int>.Lower))!.GetValue(comparison.Value);
            var parameter = AddParameter(parameters, lower, "lower");
            predicates.Add($"{extraction} >= {parameter}");
        }

        if ((bool)rangeType.GetProperty(nameof(QueryRange<int>.HasUpper))!.GetValue(comparison.Value)!) {
            var upper = rangeType.GetProperty(nameof(QueryRange<int>.Upper))!.GetValue(comparison.Value);
            var parameter = AddParameter(parameters, upper, "upper");
            predicates.Add($"{extraction} <= {parameter}");
        }

        if (predicates.Count == 0)
            throw new QueryValidationException("An open range must be omitted before provider translation.");

        return string.Join(" AND ", predicates.Select(p => $"({p})"));
    }

    private static string TranslatePattern(QueryComparison comparison, string path, List<SqlQueryParameter> parameters)
    {
        if (comparison.Value is not QueryPattern pattern)
            throw new QueryValidationException("A pattern comparison requires a QueryPattern value.");

        var parameter = AddParameter(parameters, pattern.Value, "pattern");
        var flags = pattern.CaseSensitive ? "c" : "i";
        return $"REGEXP_LIKE(COALESCE(JSON_VALUE([Payload], N'{path}'), N''), {parameter}, '{flags}')";
    }

    private static string CreateOrdering(CompiledQuery query)
    {
        if (query.Ordering.Count == 0)
            throw new QueryValidationException("Compiled queries must carry deterministic key ordering.");

        return string.Join(", ", query.Ordering.Select(order =>
        {
            var path = ValidateJsonPath(order.PropertyPath);
            var type = order.PropertyType ?? typeof(string);
            var expression = GetEffectiveType(type) == typeof(string)
                ? $"JSON_VALUE([Payload], N'{path}') COLLATE {CaseSensitiveCollation}"
                : CreateTypedExtraction(path, type);
            return $"{expression} {(order.Direction == QuerySortDirection.Descending ? "DESC" : "ASC")}";
        }));
    }

    private static string CreateTypedExtraction(string jsonPath, Type valueType)
    {
        return $"TRY_CONVERT({GetSqlType(valueType)}, JSON_VALUE([Payload], N'{jsonPath}'))";
    }

    private static string ValidateJsonPath(string propertyPath)
    {
        if (string.IsNullOrWhiteSpace(propertyPath))
            throw new QueryValidationException("A query property path is required.");

        var segments = propertyPath.Split('.');
        if (segments.Any(segment => !PathSegmentPattern.IsMatch(segment)))
            throw new QueryValidationException($"The query property path '{propertyPath}' is not a supported SQL JSON path.");

        return "$." + string.Join(".", segments.Select(ToCamelCase));
    }

    private static string ToCamelCase(string segment)
    {
        return JsonNamingPolicy.CamelCase.ConvertName(segment);
    }

    private static bool IsSupportedScalarType(Type type)
    {
        return type == typeof(bool) || type == typeof(Guid) || IsSupportedRangeBoundaryType(type);
    }

    private static bool IsSupportedRangeBoundaryType(Type type)
    {
        return type == typeof(byte) || type == typeof(short) || type == typeof(int) || type == typeof(long) ||
               type == typeof(float) || type == typeof(double) || type == typeof(decimal);
    }

    private static Type GetEffectiveType(Type type)
    {
        return Nullable.GetUnderlyingType(type) ?? type;
    }

    private static string GetSqlType(Type type)
    {
        var effectiveType = GetEffectiveType(type);
        if (effectiveType == typeof(bool)) return "bit";
        if (effectiveType == typeof(byte)) return "tinyint";
        if (effectiveType == typeof(short)) return "smallint";
        if (effectiveType == typeof(int)) return "int";
        if (effectiveType == typeof(long)) return "bigint";
        if (effectiveType == typeof(float)) return "real";
        if (effectiveType == typeof(double)) return "float";
        if (effectiveType == typeof(decimal)) return "decimal(38, 10)";
        if (effectiveType == typeof(Guid)) return "uniqueidentifier";
        if (effectiveType == typeof(string)) return "nvarchar(4000)";
        throw new QueryValidationException($"The value type {type.Name} is not supported by SQL Server query translation.");
    }

    private static string AddParameter(List<SqlQueryParameter> parameters, object? value, string prefix)
    {
        var name = $"@__{prefix}{parameters.Count}";
        var normalised = NormaliseParameterValue(value);
        parameters.Add(normalised is decimal
            ? new SqlQueryParameter(name, normalised, SqlDbType.Decimal, 38, 10)
            : new SqlQueryParameter(name, normalised));
        return name;
    }

    private static object? NormaliseParameterValue(object? value)
    {
        if (value is decimal decimalValue)
            ValidateDecimalValue(decimalValue);

        return value;
    }

    private static void ValidateDecimalValue(decimal value)
    {
        var fractionalDigits = (decimal.GetBits(value)[3] >> 16) & 0x7f;
        if (fractionalDigits > 10 || CountIntegerDigits(value) + fractionalDigits > 15)
            throw new QueryValidationException(
                "SQL Server decimal querying supports at most 15 total integer and fractional digits, with at most 10 fractional digits.");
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
