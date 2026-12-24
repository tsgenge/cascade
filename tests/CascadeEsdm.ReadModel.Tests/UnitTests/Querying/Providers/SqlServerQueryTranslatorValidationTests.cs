using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.Storage.SqlServer;
using FluentAssertions;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Querying.Providers;

public class SqlServerQueryTranslatorValidationTests
{
    [Fact]
    public void TranslateProjectionSelection_WhenSelectionTypeIsUnsupported_ThrowsValidationException()
    {
        var act = () => SqlServerQueryTranslator.TranslateProjectionSelection(new UnsupportedProjectionSelection(), []);

        act.Should().Throw<QueryValidationException>()
            .WithMessage($"Unsupported projection row selection {nameof(UnsupportedProjectionSelection)}.");
    }

    [Fact]
    public void TranslateProjectionSelection_WhenOperationIsUnsupported_ThrowsValidationException()
    {
        var selection = new ProjectionPropertySelection("RelatedId", Guid.NewGuid(), (ProjectionRowOperation)999);

        var act = () => SqlServerQueryTranslator.TranslateProjectionSelection(selection, []);

        act.Should().Throw<QueryValidationException>()
            .WithMessage("Unsupported projection row operation 999.");
    }

    [Fact]
    public void CreateIndexedPage_WhenPredicateTypeIsUnsupported_ThrowsValidationException()
    {
        var query = CreateQuery(new UnsupportedQueryPredicate());

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>()
            .WithMessage($"Unsupported query predicate {nameof(UnsupportedQueryPredicate)}.");
    }

    [Fact]
    public void CreateIndexedPage_WhenOperatorIsUnsupported_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Name", (QueryPredicateOperator)999, "value", typeof(string)));

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>()
            .WithMessage("Unsupported query operator 999.");
    }

    [Fact]
    public void CreateIndexedPage_WhenEqualityValueTypeIsUnsupported_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Occurred", QueryPredicateOperator.Equal,
            DateTimeOffset.UnixEpoch, typeof(DateTimeOffset)));

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>()
            .WithMessage("The value type DateTimeOffset is not supported by SQL Server query translation.");
    }

    [Fact]
    public void CreateIndexedPage_WhenStringContainmentValueIsNotString_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Name", QueryPredicateOperator.StringContains, 12, typeof(int)));

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>()
            .WithMessage("String containment requires a string filter value.");
    }

    [Fact]
    public void CreateIndexedPage_WhenArrayElementTypeIsUnsupported_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Occurrences", QueryPredicateOperator.ArrayContains,
            DateTimeOffset.UnixEpoch, typeof(DateTimeOffset)));

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>()
            .WithMessage("The array element type DateTimeOffset is not supported by SQL Server query translation.");
    }

    [Fact]
    public void CreateIndexedPage_WhenRangeValueTypeIsNotQueryRange_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Count", QueryPredicateOperator.Range,
            QueryRange<int>.Between(1, 2), typeof(string)));

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>()
            .WithMessage("A range comparison requires a QueryRange<T> value.");
    }

    [Fact]
    public void CreateIndexedPage_WhenRangeIsOpen_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Count", QueryPredicateOperator.Range,
            QueryRange<int>.Open(), typeof(QueryRange<int>)));

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>()
            .WithMessage("An open range must be omitted before provider translation.");
    }

    [Fact]
    public void CreateIndexedPage_WhenPatternValueIsNotQueryPattern_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison("Name", QueryPredicateOperator.Pattern, "abc", typeof(string)));

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>()
            .WithMessage("A pattern comparison requires a QueryPattern value.");
    }

    [Fact]
    public void CreateIndexedPage_WhenPropertyPathIsEmpty_ThrowsValidationException()
    {
        var query = CreateQuery(new QueryComparison(" ", QueryPredicateOperator.Equal, "value", typeof(string)));

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>()
            .WithMessage("A query property path is required.");
    }

    [Fact]
    public void CreateIndexedPage_WhenOrderingTypeIsUnsupported_ThrowsValidationException()
    {
        var query = CreateQuery(null, [new QuerySortField("Occurred", QuerySortDirection.Ascending, typeof(DateTimeOffset))]);

        var act = () => SqlServerQueryTranslator.CreateIndexedPage(query, new("scope"), new IndexedQueryPageRequest(0, 10), out _);

        act.Should().Throw<QueryValidationException>()
            .WithMessage("The value type DateTimeOffset is not supported by SQL Server query translation.");
    }

    private static CompiledQuery CreateQuery(QueryPredicate? predicate, IReadOnlyList<QuerySortField>? ordering = null)
    {
        return new CompiledQuery(typeof(object), "Id", predicate,
            ordering ?? [new QuerySortField("Id", QuerySortDirection.Ascending, typeof(Guid))]);
    }

    private sealed record UnsupportedProjectionSelection : ProjectionRowSelection;
    private sealed record UnsupportedQueryPredicate : QueryPredicate;
}
