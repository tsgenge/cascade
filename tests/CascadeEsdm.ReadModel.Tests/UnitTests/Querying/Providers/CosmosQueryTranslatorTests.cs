using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.Storage.CosmosDb;
using FluentAssertions;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Querying.Providers;

public class CosmosQueryTranslatorTests
{
    [Fact]
    public void CreateSingle_WhenLogicalKeyIsNotDocumentId_UsesNestedViewKeyPredicate()
    {
        var query = CreateQuery(null, keyPropertyPath: "AlternateKey");
        var key = Guid.NewGuid();

        var sql = CosmosQueryTranslator.CreateSingle(query, key, new ViewScope("scope-one"));

        sql.Text.Should().Contain("c.view.alternateKey = @__key");
        sql.Text.Should().NotContain("c.id = @__key");
        sql.Parameters.Should().Contain(p => p.Name == "@__key" && (string?)p.Value == key.ToString());
    }

    [Fact]
    public void CreateContinuousPage_ParameterisesModelScopeAndValues()
    {
        var predicate = new AndQueryPredicate([
            new QueryComparison("Name", QueryPredicateOperator.Equal, "O'Hare", typeof(string)),
            new QueryComparison("Count", QueryPredicateOperator.Range, QueryRange<int>.Between(2, 9), typeof(QueryRange<int>))
        ]);
        var query = CreateQuery(predicate);

        var sql = CosmosQueryTranslator.CreateContinuousPage(query, new ViewScope("scope-one"));

        sql.Text.Should().StartWith("SELECT * FROM c WHERE c.type = @__type AND c.partitionKey = @__scope");
        sql.Text.Should().NotContain("O'Hare");
        sql.Text.Should().Contain("c.view.name = @__value");
        sql.Text.Should().Contain("c.view.count >= @__lower");
        sql.Text.Should().Contain("c.view.count <= @__upper");
        sql.Text.Should().Contain("ORDER BY c.view.id ASC");
        sql.Parameters.Should().Contain(p => p.Name == "@__type" && (string?)p.Value == typeof(TranslatorModel).Name);
        sql.Parameters.Should().Contain(p => p.Name == "@__scope" && (string?)p.Value == "scope-one");
        sql.Parameters.Select(p => p.Value).Should().Contain("O'Hare");
        sql.Parameters.Select(p => p.Value).Should().Contain(2);
        sql.Parameters.Select(p => p.Value).Should().Contain(9);
    }

    [Fact]
    public void CreateContinuousPage_StringContainmentIsCaseInsensitiveAndArrayContainsIsSingleValue()
    {
        var id = Guid.NewGuid();
        var predicate = new AndQueryPredicate([
            new QueryComparison("Description", QueryPredicateOperator.StringContains, "MixedCase", typeof(string)),
            new QueryComparison("RelatedIds", QueryPredicateOperator.ArrayContains, id, typeof(Guid))
        ]);
        var query = CreateQuery(predicate);

        var sql = CosmosQueryTranslator.CreateContinuousPage(query, new ViewScope("scope"));

        sql.Text.Should().Contain("CONTAINS(c.view.description, @__value");
        sql.Text.Should().Contain(", true)");
        sql.Text.Should().Contain("ARRAY_CONTAINS(c.view.relatedIds, @__value");
        sql.Parameters.Should().Contain(p => Equals(p.Value, id));
    }

    [Fact]
    public void CreateContinuousPage_PatternUsesRegexMatchWithExpectedCaseModifier()
    {
        var insensitive = CreateQuery(new QueryComparison("Name", QueryPredicateOperator.Pattern,
            QueryPattern.CaseInsensitiveMatch("^a+$"), typeof(QueryPattern)));
        var sensitive = CreateQuery(new QueryComparison("Name", QueryPredicateOperator.Pattern,
            QueryPattern.CaseSensitiveMatch("^a+$"), typeof(QueryPattern)));

        var insensitiveSql = CosmosQueryTranslator.CreateContinuousPage(insensitive, new ViewScope("scope"));
        var sensitiveSql = CosmosQueryTranslator.CreateContinuousPage(sensitive, new ViewScope("scope"));

        insensitiveSql.Text.Should().Contain("RegexMatch(c.view.name, @__pattern");
        insensitiveSql.Text.Should().Contain(", \"i\")");
        sensitiveSql.Text.Should().Contain("RegexMatch(c.view.name, @__pattern");
        sensitiveSql.Text.Should().Contain(", \"\")");
    }

    [Fact]
    public void CreateContinuousPage_CombinesMultiTargetPredicatesWithOrAndSeparatePropertiesWithAnd()
    {
        var predicate = new AndQueryPredicate([
            new OrQueryPredicate([
                new QueryComparison("Name", QueryPredicateOperator.StringContains, "mixed", typeof(string)),
                new QueryComparison("Description", QueryPredicateOperator.StringContains, "mixed", typeof(string))
            ]),
            new QueryComparison("Active", QueryPredicateOperator.Equal, true, typeof(bool))
        ]);
        var query = CreateQuery(predicate);

        var sql = CosmosQueryTranslator.CreateContinuousPage(query, new ViewScope("scope"));

        sql.Text.Should().Contain(") OR (");
        sql.Text.Should().Contain(") AND (");
    }

    [Fact]
    public void CreateContinuousPage_WhenPropertyHasAcronym_UsesSystemTextJsonCamelCasePath()
    {
        var query = CreateQuery(new QueryComparison("URLValue", QueryPredicateOperator.Equal,
            "https://example.test", typeof(string)));

        var sql = CosmosQueryTranslator.CreateContinuousPage(query, new ViewScope("scope"));

        sql.Text.Should().Contain("c.view.urlValue");
        sql.Text.Should().NotContain("c.view.uRLValue");
    }

    [Fact]
    public void CreateContinuousPage_WhenDecimalUsesDocumentedPrecision_PreservesTypedParameterValues()
    {
        var equality = 99999.0000000001m;
        var lower = 1.0000000001m;
        var upper = 2.0000000001m;
        var predicate = new AndQueryPredicate([
            new QueryComparison("Amount", QueryPredicateOperator.Equal, equality, typeof(decimal)),
            new QueryComparison("Amount", QueryPredicateOperator.Range,
                QueryRange<decimal>.Between(lower, upper), typeof(QueryRange<decimal>))
        ]);
        var query = CreateQuery(predicate);

        var sql = CosmosQueryTranslator.CreateContinuousPage(query, new ViewScope("scope"));

        sql.Parameters.Select(p => p.Value).Should().Contain(equality);
        sql.Parameters.Select(p => p.Value).Should().Contain(lower);
        sql.Parameters.Select(p => p.Value).Should().Contain(upper);
    }

    [Fact]
    public void CreateContinuousPage_WhenDecimalIsOutsideDocumentedPrecisionOrRange_ThrowsValidationException()
    {
        var excessiveScale = CreateQuery(new QueryComparison("Amount", QueryPredicateOperator.Equal,
            1.00000000001m, typeof(decimal)));
        var excessiveMagnitude = CreateQuery(new QueryComparison("Amount", QueryPredicateOperator.Equal,
            999999.0000000001m, typeof(decimal)));

        var scaleAct = () => CosmosQueryTranslator.CreateContinuousPage(excessiveScale, new ViewScope("scope"));
        var magnitudeAct = () => CosmosQueryTranslator.CreateContinuousPage(excessiveMagnitude, new ViewScope("scope"));

        scaleAct.Should().Throw<QueryValidationException>().WithMessage("*at most 10 fractional digits*");
        magnitudeAct.Should().Throw<QueryValidationException>().WithMessage("*15 total integer and fractional digits*");
    }

    [Fact]
    public void CreateContinuousPage_WhenNullableRangeBoundaryIsNull_OmitsThatComparison()
    {
        var upperOnly = CreateQuery(new QueryComparison("OptionalCount", QueryPredicateOperator.Range,
            QueryRange<int?>.Between(null, 5), typeof(QueryRange<int?>)));
        var lowerOnly = CreateQuery(new QueryComparison("OptionalCount", QueryPredicateOperator.Range,
            QueryRange<int?>.Between(5, null), typeof(QueryRange<int?>)));

        var upperSql = CosmosQueryTranslator.CreateContinuousPage(upperOnly, new ViewScope("scope"));
        var lowerSql = CosmosQueryTranslator.CreateContinuousPage(lowerOnly, new ViewScope("scope"));

        upperSql.Text.Should().NotContain("c.view.optionalCount >=");
        upperSql.Text.Should().Contain("c.view.optionalCount <=");
        upperSql.Parameters.Select(p => p.Value).Should().Contain(5);
        lowerSql.Text.Should().Contain("c.view.optionalCount >=");
        lowerSql.Text.Should().NotContain("c.view.optionalCount <=");
        lowerSql.Parameters.Select(p => p.Value).Should().Contain(5);
    }

    [Fact]
    public void CreateContinuousPage_WhenRangeBoundaryTypeIsNotCommonNumeric_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Occurred", QueryPredicateOperator.Range,
            QueryRange<DateTimeOffset>.Between(DateTimeOffset.UnixEpoch, DateTimeOffset.UtcNow),
            typeof(QueryRange<DateTimeOffset>)));

        var act = () => CosmosQueryTranslator.CreateContinuousPage(query, new ViewScope("scope"));

        act.Should().Throw<QueryValidationException>().WithMessage("*range boundary type*");
    }

    [Fact]
    public void CreateContinuousPage_WhenPathIsNotWhitelisted_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Name;SELECT", QueryPredicateOperator.Equal,
            "value", typeof(string)));

        var act = () => CosmosQueryTranslator.CreateContinuousPage(query, new ViewScope("scope"));

        act.Should().Throw<QueryValidationException>().WithMessage("*not a supported Cosmos document path*");
    }

    [Fact]
    public void CreateContinuousPage_WhenOrderingMissing_ThrowsValidationException()
    {
        var query = CreateQuery(null, []);

        var act = () => CosmosQueryTranslator.CreateContinuousPage(query, new ViewScope("scope"));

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
