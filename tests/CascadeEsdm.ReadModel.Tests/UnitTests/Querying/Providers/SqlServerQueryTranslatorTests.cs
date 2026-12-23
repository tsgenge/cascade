using System.Data;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.Storage.SqlServer;
using FluentAssertions;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Querying.Providers;

public class SqlServerQueryTranslatorTests
{
    [Fact]
    public void CreateSingle_ParameterisesModelScopeAndKey()
    {
        var query = CreateQuery(null);
        var key = Guid.NewGuid();

        var sql = SqlServerQueryTranslator.CreateSingle(query, key, new ViewScope("scope-one"));

        sql.Text.Should().Contain("WHERE [ModelType] = @__modelType AND [Scope] = @__scope AND [RowKey] = @__key");
        sql.Parameters.Should().Contain(p => p.Name == "@__modelType" && (string?)p.Value == typeof(TranslatorModel).FullName);
        sql.Parameters.Should().Contain(p => p.Name == "@__scope" && (string?)p.Value == "scope-one");
        sql.Parameters.Should().Contain(p => p.Name == "@__key" && Equals(p.Value, key));
    }

    [Fact]
    public void CreateSingle_WhenLogicalKeyIsNotRowId_UsesTypedJsonKeyPredicate()
    {
        var query = CreateQuery(null, keyPropertyPath: "AlternateKey");
        var key = Guid.NewGuid();

        var sql = SqlServerQueryTranslator.CreateSingle(query, key, new ViewScope("scope-one"));

        sql.Text.Should().Contain("TRY_CONVERT(uniqueidentifier, JSON_VALUE([Payload], N'$.alternateKey')) = @__key");
        sql.Text.Should().NotContain("[RowKey] = @__key");
        sql.Parameters.Should().Contain(p => p.Name == "@__key" && Equals(p.Value, key));
    }

    [Fact]
    public void CreateIndexedPage_UsesTypedParametersAndDoesNotConcatenateValues()
    {
        var predicate = new AndQueryPredicate([
            new QueryComparison("Name", QueryPredicateOperator.Equal, "O'Hare", typeof(string)),
            new QueryComparison("Count", QueryPredicateOperator.Range, QueryRange<int>.Between(2, 9), typeof(QueryRange<int>)),
            new QueryComparison("Name", QueryPredicateOperator.Pattern, QueryPattern.CaseInsensitiveMatch("^a+$"), typeof(QueryPattern))
        ]);
        var query = CreateQuery(predicate);

        var sql = SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"), new IndexedQueryPageRequest(2, 25), out var count);

        sql.Text.Should().NotContain("O'Hare");
        sql.Text.Should().Contain("COLLATE Latin1_General_100_BIN2 = @__value");
        sql.Text.Should().Contain("TRY_CONVERT(int, JSON_VALUE([Payload], N'$.count'))");
        sql.Text.Should().Contain("REGEXP_LIKE");
        sql.Text.Should().Contain("'i'");
        sql.Text.Should().Contain("OFFSET @__offset");
        sql.Text.Should().Contain("FETCH NEXT @__pageSize");
        sql.Parameters.Select(p => p.Value).Should().Contain("O'Hare");
        sql.Parameters.Select(p => p.Value).Should().Contain(2);
        sql.Parameters.Select(p => p.Value).Should().Contain(9);
        sql.Parameters.Select(p => p.Value).Should().Contain("^a+$");
        count.Text.Should().Contain("COUNT_BIG(1)");
        count.Text.Should().NotContain("OFFSET");
    }

    [Fact]
    public void CreateIndexedPage_StringContainmentUsesExplicitCaseInsensitiveCollation()
    {
        var query = CreateQuery(new QueryComparison("Description", QueryPredicateOperator.StringContains,
            "MixedCase", typeof(string)));

        var sql = SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10), out _);

        sql.Text.Should().Contain("CHARINDEX");
        sql.Text.Should().Contain("Latin1_General_100_CI_AI");
        sql.Text.Should().NotContain("MixedCase COLLATE");
    }

    [Fact]
    public void CreateIndexedPage_ArrayContainsUsesOpenJsonAndTypedComparison()
    {
        var id = Guid.NewGuid();
        var query = CreateQuery(new QueryComparison("RelatedIds", QueryPredicateOperator.ArrayContains, id, typeof(Guid)));

        var sql = SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10), out _);

        sql.Text.Should().Contain("OPENJSON([Payload], N'$.relatedIds')");
        sql.Text.Should().Contain("TRY_CONVERT(uniqueidentifier, [value])");
        sql.Parameters.Should().Contain(p => Equals(p.Value, id));
    }

    [Fact]
    public void CreateIndexedPage_OrderingUsesConfiguredTypesAndCamelCaseJsonPaths()
    {
        var query = CreateQuery(null, [
            new QuerySortField("Name", QuerySortDirection.Descending, typeof(string)),
            new QuerySortField("Count", QuerySortDirection.Ascending, typeof(int)),
            new QuerySortField("Id", QuerySortDirection.Ascending, typeof(Guid))
        ]);

        var sql = SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10), out _);

        sql.Text.Should().Contain("JSON_VALUE([Payload], N'$.name') COLLATE Latin1_General_100_BIN2 DESC");
        sql.Text.Should().Contain("TRY_CONVERT(int, JSON_VALUE([Payload], N'$.count')) ASC");
        sql.Text.Should().Contain("TRY_CONVERT(uniqueidentifier, JSON_VALUE([Payload], N'$.id')) ASC");
    }

    [Fact]
    public void CreateIndexedPage_WhenOffsetMultiplicationWouldOverflowInt32_UsesInt64Parameter()
    {
        var query = CreateQuery(null);

        SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"),
            new IndexedQueryPageRequest(1_100_000, 2_000_000), out _);

        var sql = SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"),
            new IndexedQueryPageRequest(1_100_000, 2_000_000), out _);
        sql.Parameters.Should().Contain(p => p.Name.Contains("offset") && p.Value is long &&
            (long)p.Value == 2_200_000_000_000L);
    }

    [Fact]
    public void CreateIndexedPage_WhenPropertyHasAcronym_UsesSystemTextJsonCamelCasePath()
    {
        var query = CreateQuery(new QueryComparison("URLValue", QueryPredicateOperator.Equal,
            "https://example.test", typeof(string)));

        var sql = SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10), out _);

        sql.Text.Should().Contain("N'$.urlValue'");
        sql.Text.Should().NotContain("N'$.uRLValue'");
    }

    [Fact]
    public void CreateIndexedPage_WhenDecimalUsesDocumentedPrecision_PreservesItInTypedParametersAndOrdering()
    {
        var equality = 99999.0000000001m;
        var lower = 1.0000000001m;
        var upper = 2.0000000001m;
        var predicate = new AndQueryPredicate([
            new QueryComparison("Amount", QueryPredicateOperator.Equal, equality, typeof(decimal)),
            new QueryComparison("Amount", QueryPredicateOperator.Range,
                QueryRange<decimal>.Between(lower, upper), typeof(QueryRange<decimal>))
        ]);
        var query = CreateQuery(predicate, [
            new QuerySortField("Amount", QuerySortDirection.Ascending, typeof(decimal)),
            new QuerySortField("Id", QuerySortDirection.Ascending, typeof(Guid))
        ]);

        var sql = SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10), out var count);

        sql.Text.Should().Contain("TRY_CONVERT(decimal(38, 10), JSON_VALUE([Payload], N'$.amount'))");
        var decimalParameters = sql.Parameters.Where(p => p.DbType == SqlDbType.Decimal).ToArray();
        decimalParameters.Should().HaveCount(3);
        decimalParameters.Should().OnlyContain(p => p.Precision == 38 && p.Scale == 10);
        decimalParameters.Select(p => p.Value).Should().Equal(equality, lower, upper);
        count.Parameters.Where(p => p.DbType == SqlDbType.Decimal).Should().HaveCount(3);
    }

    [Fact]
    public void CreateIndexedPage_WhenDecimalHasMoreThanTenFractionalDigits_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Amount", QueryPredicateOperator.Equal,
            1.00000000001m, typeof(decimal)));

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>().WithMessage("*at most 10 fractional digits*");
    }

    [Fact]
    public void CreateIndexedPage_WhenDecimalExceedsDocumentedDigitLimit_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Amount", QueryPredicateOperator.Equal,
            999999.0000000001m, typeof(decimal)));

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>().WithMessage("*15 total integer and fractional digits*");
    }

    [Fact]
    public void CreateIndexedPage_WhenDecimalRangeBoundaryHasMoreThanTenFractionalDigits_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Amount", QueryPredicateOperator.Range,
            QueryRange<decimal>.Between(1.00000000001m, 2m), typeof(QueryRange<decimal>)));

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>().WithMessage("*at most 10 fractional digits*");
    }

    [Fact]
    public void CreateIndexedPage_WhenNullableRangeBoundaryIsNull_OmitsThatComparison()
    {
        var upperOnly = CreateQuery(new QueryComparison("OptionalCount", QueryPredicateOperator.Range,
            QueryRange<int?>.Between(null, 5), typeof(QueryRange<int?>)));
        var lowerOnly = CreateQuery(new QueryComparison("OptionalCount", QueryPredicateOperator.Range,
            QueryRange<int?>.Between(5, null), typeof(QueryRange<int?>)));

        var upperSql = SqlServerQueryTranslator.CreateIndexedPage(upperOnly, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10), out _);
        var lowerSql = SqlServerQueryTranslator.CreateIndexedPage(lowerOnly, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10), out _);

        upperSql.Text.Should().NotContain(">= @__lower");
        upperSql.Text.Should().Contain("<= @__upper");
        upperSql.Parameters.Select(p => p.Value).Should().Contain(5);
        lowerSql.Text.Should().Contain(">= @__lower");
        lowerSql.Text.Should().NotContain("<= @__upper");
        lowerSql.Parameters.Select(p => p.Value).Should().Contain(5);
    }

    [Fact]
    public void CreateIndexedPage_WhenRangeBoundaryTypeIsNotCommonNumeric_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Occurred", QueryPredicateOperator.Range,
            QueryRange<DateTimeOffset>.Between(DateTimeOffset.UnixEpoch, DateTimeOffset.UtcNow),
            typeof(QueryRange<DateTimeOffset>)));

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>().WithMessage("*range boundary type*");
    }

    [Fact]
    public void CreateIndexedPage_WhenPathIsNotWhitelisted_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Name;DROP TABLE", QueryPredicateOperator.Equal,
            "value", typeof(string)));

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>().WithMessage("*not a supported SQL JSON path*");
    }

    [Fact]
    public void CreateIndexedPage_WhenOrderingMissing_ThrowsValidationException()
    {
        var query = CreateQuery(null, []);

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new ViewScope("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>().WithMessage("*deterministic key ordering*");
    }

    private static CompiledQuery CreateQuery(QueryPredicate? predicate, IReadOnlyList<QuerySortField>? ordering = null,
        string keyPropertyPath = "Id")
    {
        return new CompiledQuery(typeof(TranslatorModel), keyPropertyPath, predicate,
            ordering ?? [new QuerySortField("Id", QuerySortDirection.Ascending, typeof(Guid))]);
    }

    private sealed class TranslatorModel
    {
        public Guid Id { get; set; }
    }
}
