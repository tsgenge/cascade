using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.Storage.CosmosDb;
using FluentAssertions;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Querying.Providers;

public class CosmosQueryTranslatorValidationTests
{
    [Fact]
    public void TranslateProjectionSelection_WhenSelectionTypeIsUnsupported_ThrowsValidationException()
    {
        var act = () => CosmosQueryTranslator.TranslateProjectionSelection(new UnsupportedProjectionSelection(), []);

        act.Should().Throw<QueryValidationException>()
            .WithMessage($"Unsupported projection row selection {nameof(UnsupportedProjectionSelection)}.");
    }

    [Fact]
    public void TranslateProjectionSelection_WhenOperationIsUnsupported_ThrowsValidationException()
    {
        var selection = new ProjectionPropertySelection("RelatedId", Guid.NewGuid(), (ProjectionRowOperation)999);

        var act = () => CosmosQueryTranslator.TranslateProjectionSelection(selection, []);

        act.Should().Throw<QueryValidationException>()
            .WithMessage("Unsupported projection row operation 999.");
    }

    [Fact]
    public void CreateContinuousPage_WhenPredicateTypeIsUnsupported_ThrowsValidationException()
    {
        var query = CreateQuery(new UnsupportedQueryPredicate());

        var act = () => CosmosQueryTranslator.CreateContinuousPage(query, new("scope"));

        act.Should().Throw<QueryValidationException>()
            .WithMessage($"Unsupported query predicate {nameof(UnsupportedQueryPredicate)}.");
    }

    [Fact]
    public void CreateContinuousPage_WhenOperatorIsUnsupported_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Name", (QueryPredicateOperator)999, "value", typeof(string)));

        var act = () => CosmosQueryTranslator.CreateContinuousPage(query, new("scope"));

        act.Should().Throw<QueryValidationException>()
            .WithMessage("Unsupported query operator 999.");
    }

    [Fact]
    public void CreateContinuousPage_WhenEqualityValueTypeIsUnsupported_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Occurred", QueryPredicateOperator.Equal,
            DateTimeOffset.UnixEpoch, typeof(DateTimeOffset)));

        var act = () => CosmosQueryTranslator.CreateContinuousPage(query, new("scope"));

        act.Should().Throw<QueryValidationException>()
            .WithMessage("The value type DateTimeOffset is not supported by Cosmos query translation.");
    }

    [Fact]
    public void CreateContinuousPage_WhenStringContainmentValueIsNotString_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Name", QueryPredicateOperator.StringContains, 12, typeof(int)));

        var act = () => CosmosQueryTranslator.CreateContinuousPage(query, new("scope"));

        act.Should().Throw<QueryValidationException>()
            .WithMessage("String containment requires a string filter value.");
    }

    [Fact]
    public void CreateContinuousPage_WhenArrayElementTypeIsUnsupported_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Occurrences", QueryPredicateOperator.ArrayContains,
            DateTimeOffset.UnixEpoch, typeof(DateTimeOffset)));

        var act = () => CosmosQueryTranslator.CreateContinuousPage(query, new("scope"));

        act.Should().Throw<QueryValidationException>()
            .WithMessage("The array element type DateTimeOffset is not supported by Cosmos query translation.");
    }

    [Fact]
    public void CreateContinuousPage_WhenRangeValueTypeIsNotQueryRange_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Count", QueryPredicateOperator.Range,
            QueryRange<int>.Between(1, 2), typeof(string)));

        var act = () => CosmosQueryTranslator.CreateContinuousPage(query, new("scope"));

        act.Should().Throw<QueryValidationException>()
            .WithMessage("A range comparison requires a QueryRange<T> value.");
    }

    [Fact]
    public void CreateContinuousPage_WhenRangeIsOpen_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Count", QueryPredicateOperator.Range,
            QueryRange<int>.Open(), typeof(QueryRange<int>)));

        var act = () => CosmosQueryTranslator.CreateContinuousPage(query, new("scope"));

        act.Should().Throw<QueryValidationException>()
            .WithMessage("An open range must be omitted before provider translation.");
    }

    [Fact]
    public void CreateContinuousPage_WhenPatternValueIsNotQueryPattern_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Name", QueryPredicateOperator.Pattern, "abc", typeof(string)));

        var act = () => CosmosQueryTranslator.CreateContinuousPage(query, new("scope"));

        act.Should().Throw<QueryValidationException>()
            .WithMessage("A pattern comparison requires a QueryPattern value.");
    }

    [Fact]
    public void CreateContinuousPage_WhenPropertyPathIsEmpty_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison(" ", QueryPredicateOperator.Equal, "value", typeof(string)));

        var act = () => CosmosQueryTranslator.CreateContinuousPage(query, new("scope"));

        act.Should().Throw<QueryValidationException>()
            .WithMessage("A query property path is required.");
    }

    [Fact]
    public void CreateContinuousPage_WhenEnumValueUsesSupportedDeclaredType_ConvertsEnumToUnderlyingValue()
    {
        var query = CreateQuery(new QueryComparison("Count", QueryPredicateOperator.Equal,
            TestEnum.Second, typeof(int)));

        var sql = CosmosQueryTranslator.CreateContinuousPage(query, new("scope"));

        sql.Parameters.Select(p => p.Value).Should().Contain(1);
    }

    private static CompiledQuery CreateQuery(QueryPredicate? predicate)
    {
        return new CompiledQuery(typeof(object), "Id", predicate,
            [new QuerySortField("Id", QuerySortDirection.Ascending, typeof(Guid))]);
    }

    private enum TestEnum
    {
        Second = 1
    }

    private sealed record UnsupportedProjectionSelection : ProjectionRowSelection;
    private sealed record UnsupportedQueryPredicate : QueryPredicate;
}
