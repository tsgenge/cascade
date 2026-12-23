using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.ReadModel.Querying;
using FluentAssertions;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Querying;

public class QueryConfigurationTests
{
    [Fact]
    public void Build_WhenKeyMissing_ThrowsQueryConfigurationException()
    {
        var act = () => new MissingKeyQueryConfiguration().Build();

        act.Should().Throw<QueryConfigurationException>()
            .WithMessage("*logical Guid key mapping*");
    }

    [Fact]
    public void Compile_WhenOptionalValuesNull_OmitsTheirPredicates()
    {
        var template = new TestQueryConfiguration().Build();
        var filter = new TestQueryFilter { Active = false };

        var compiled = template.Compile(filter);

        compiled.Predicate.Should().BeOfType<QueryComparison>()
            .Which.Operator.Should().Be(QueryPredicateOperator.Equal);
        compiled.Predicate.Should().BeOfType<QueryComparison>()
            .Which.Value.Should().Be(false);
    }

    [Fact]
    public void Compile_WhenMultiplePredicates_CombinesDifferentFilterPropertiesWithAnd()
    {
        var template = new TestQueryConfiguration().Build();
        var filter = new TestQueryFilter
        {
            Name = "exact",
            Search = "mixed",
            Active = true
        };

        var compiled = template.Compile(filter);

        var and = compiled.Predicate.Should().BeOfType<AndQueryPredicate>().Subject;
        and.Predicates.Should().HaveCount(3);
    }

    [Fact]
    public void Compile_WhenFilterMapsMultipleModelProperties_CombinesThemWithOr()
    {
        var template = new TestQueryConfiguration().Build();
        var filter = new TestQueryFilter { Search = "mixed" };

        var compiled = template.Compile(filter);

        var and = compiled.Predicate.Should().BeOfType<AndQueryPredicate>().Subject;
        var or = and.Predicates.Should().ContainSingle(p => p is OrQueryPredicate)
            .Subject.Should().BeOfType<OrQueryPredicate>().Subject;
        or.Predicates.Should().HaveCount(2);
        or.Predicates.Cast<QueryComparison>().Select(c => c.PropertyPath)
            .Should().BeEquivalentTo(nameof(TestQueryModel.Name), nameof(TestQueryModel.Description));
        or.Predicates.Cast<QueryComparison>().Should().OnlyContain(c =>
            c.Operator == QueryPredicateOperator.StringContains && (string?)c.Value == "mixed");
    }

    [Fact]
    public void Compile_WhenAllPredicateKindsConfigured_PreservesTypedRuntimeValues()
    {
        var template = new TestQueryConfiguration().Build();
        var tag = "tag-value";
        var range = new QueryRange<int>(2, 9);
        var pattern = QueryPattern.CaseInsensitiveMatch("^ab+c$");
        var filter = new TestQueryFilter
        {
            Tag = tag,
            CountRange = range,
            NamePattern = pattern
        };

        var compiled = template.Compile(filter);

        var comparisons = compiled.Predicate.Should().BeOfType<AndQueryPredicate>().Subject
            .Predicates.Cast<QueryComparison>().ToArray();
        comparisons.Single(c => c.Operator == QueryPredicateOperator.ArrayContains).Value.Should().Be(tag);
        comparisons.Single(c => c.Operator == QueryPredicateOperator.Range).Value.Should().BeSameAs(range);
        comparisons.Single(c => c.Operator == QueryPredicateOperator.Pattern).Value.Should().BeSameAs(pattern);
    }

    [Fact]
    public void Compile_AppendsLogicalKeyAscendingAsOrderingTieBreaker()
    {
        var template = new TestQueryConfiguration().Build();

        var compiled = template.Compile(new TestQueryFilter());

        compiled.Ordering.Select(o => o.PropertyPath).Should().Equal(
            nameof(TestQueryModel.Name), nameof(TestQueryModel.Count), nameof(TestQueryModel.Id));
        compiled.Ordering.Last().Direction.Should().Be(QuerySortDirection.Ascending);
    }

    [Fact]
    public void Compile_WhenNoOrderingConfigured_UsesLogicalKeyAscending()
    {
        var template = new KeyOnlyQueryConfiguration().Build();

        var compiled = template.Compile(new TestQueryFilter());

        compiled.Ordering.Should().ContainSingle()
            .Which.Should().Be(new QuerySortField(nameof(TestQueryModel.Id), QuerySortDirection.Ascending, typeof(Guid)));
    }

    [Fact]
    public void Compile_WhenRangeHasNoBoundaries_OmitsRangePredicate()
    {
        var template = new TestQueryConfiguration().Build();

        var compiled = template.Compile(new TestQueryFilter { CountRange = QueryRange<int>.Open() });

        compiled.Predicate.Should().BeOfType<QueryComparison>()
            .Which.Should().Match<QueryComparison>(c =>
                c.PropertyPath == nameof(TestQueryModel.Active) &&
                c.Operator == QueryPredicateOperator.Equal);
    }

    [Fact]
    public void QueryRange_WhenNullableBoundariesAreNull_TreatsThemAsOpen()
    {
        var upperOnly = QueryRange<int?>.Between(null, 5);
        var lowerOnly = QueryRange<int?>.Between(5, null);
        var empty = QueryRange<int?>.Between(null, null);

        upperOnly.HasLower.Should().BeFalse();
        upperOnly.HasUpper.Should().BeTrue();
        lowerOnly.HasLower.Should().BeTrue();
        lowerOnly.HasUpper.Should().BeFalse();
        empty.IsEmpty.Should().BeTrue();
    }

    [Fact]
    public void Compile_WhenNullableRangeHasOneNullBoundary_PreservesOnlyTheSuppliedBoundary()
    {
        var template = new TestQueryConfiguration().Build();
        var range = QueryRange<int?>.Between(null, 5);

        var compiled = template.Compile(new TestQueryFilter { OptionalCountRange = range });

        var comparison = compiled.Predicate.Should().BeOfType<AndQueryPredicate>().Subject
            .Predicates.Cast<QueryComparison>().Single(c => c.Operator == QueryPredicateOperator.Range);
        comparison.Value.Should().BeSameAs(range);
        range.HasLower.Should().BeFalse();
        range.HasUpper.Should().BeTrue();
    }

    [Fact]
    public void Compile_WhenBothNullableRangeBoundariesAreNull_OmitsRangePredicate()
    {
        var template = new TestQueryConfiguration().Build();

        var compiled = template.Compile(new TestQueryFilter { OptionalCountRange = QueryRange<int?>.Between(null, null) });

        compiled.Predicate.Should().BeOfType<QueryComparison>()
            .Which.Operator.Should().Be(QueryPredicateOperator.Equal);
    }

    [Fact]
    public void Compile_WhenStringContainmentIsEmpty_ThrowsValidationException()
    {
        var template = new TestQueryConfiguration().Build();

        var act = () => template.Compile(new TestQueryFilter { Search = string.Empty });

        act.Should().Throw<QueryValidationException>().WithMessage("*non-empty value*");
    }

    [Fact]
    public void QueryComparison_WhenValueIsNull_ThrowsValidationException()
    {
        var act = () => new QueryComparison(nameof(TestQueryModel.Name), QueryPredicateOperator.Equal,
            null, typeof(string));

        act.Should().Throw<QueryValidationException>().WithMessage("*null filter values must be omitted*");
    }

    [Fact]
    public void QueryPageRequest_WhenPagingIsInvalid_ThrowsArgumentOutOfRangeException()
    {
        var zeroPageSize = () => new ContinuousQueryPageRequest(0, null);
        var negativePageIndex = () => new IndexedQueryPageRequest(-1, 10);
        var zeroIndexedPageSize = () => new IndexedQueryPageRequest(0, 0);

        zeroPageSize.Should().Throw<ArgumentOutOfRangeException>().WithMessage("*Page size must be positive*");
        negativePageIndex.Should().Throw<ArgumentOutOfRangeException>().WithMessage("*zero or positive*");
        zeroIndexedPageSize.Should().Throw<ArgumentOutOfRangeException>().WithMessage("*Page size must be positive*");
    }

    [Fact]
    public void Filter_WhenConfiguredTwice_ThrowsQueryConfigurationException()
    {
        var act = () => new DuplicateFilterQueryConfiguration().Build();

        act.Should().Throw<QueryConfigurationException>().WithMessage("*already been configured*");
    }

    [Fact]
    public void Filter_WhenFilterValueCannotBeAssignedToModelProperty_ThrowsConfigurationException()
    {
        var act = () => new IncompatibleTypeQueryConfiguration().Build();

        act.Should().Throw<QueryConfigurationException>().WithMessage("*not compatible*");
    }

    [Fact]
    public void QueryRange_WhenInverted_ThrowsArgumentException()
    {
        var act = () => new QueryRange<int>(5, 2);

        act.Should().Throw<ArgumentException>().WithMessage("*lower range boundary*");
    }

    [Theory]
    [InlineData("abc(?=def)")]
    [InlineData("abc(?!def)")]
    [InlineData("(?<=abc)def")]
    [InlineData("(?<!abc)def")]
    [InlineData("(abc)\\1")]
    [InlineData("(?<name>abc)")]
    [InlineData("(?i)abc")]
    [InlineData("(?>abc)")]
    public void QueryPattern_WhenOutsideCommonSubset_ThrowsArgumentException(string pattern)
    {
        var act = () => QueryPattern.CaseSensitiveMatch(pattern);

        act.Should().Throw<ArgumentException>().WithMessage("*supported common subset*");
    }

    [Fact]
    public void QueryPattern_WhenUsingCommonGroupingAndClasses_IsAccepted()
    {
        var pattern = QueryPattern.CaseSensitiveMatch("^(?:alpha|beta)-[0-9]{2}$");

        pattern.Value.Should().Be("^(?:alpha|beta)-[0-9]{2}$");
    }

    public class TestQueryModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int Count { get; set; }
        public int? OptionalCount { get; set; }
        public bool Active { get; set; }
        public string[] Tags { get; set; } = [];
    }

    public class TestQueryFilter : IContinuousPageFilter
    {
        public AuthenticatedContext SecurityContext { get; set; } = new(new UserIdentity(Guid.NewGuid()), new Tenant(Guid.NewGuid()));
        public Guid? ParentId { get; set; }
        public int PageSize { get; set; } = 10;
        public string? ContinuationToken { get; set; }
        public string? Name { get; set; }
        public string? Search { get; set; }
        public string? Tag { get; set; }
        public QueryRange<int>? CountRange { get; set; }
        public QueryRange<int?>? OptionalCountRange { get; set; }
        public QueryPattern? NamePattern { get; set; }
        public bool Active { get; set; }
        public object? UntypedName { get; set; }
    }

    private class TestQueryConfiguration : QueryConfiguration<TestQueryModel, TestQueryFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<TestQueryModel, TestQueryFilter> query)
        {
            query.Key(x => x.Id)
                .Filter(x => x.Name).EqualTo(x => x.Name)
                .Filter(x => x.Search).StringContainsIn(x => x.Name, x => x.Description)
                .Filter(x => x.Tag).ArrayContainsIn(x => x.Tags)
                .Filter(x => x.CountRange).RangeOf(x => x.Count)
                .Filter(x => x.OptionalCountRange).RangeOf(x => x.OptionalCount)
                .Filter(x => x.NamePattern).PatternIn(x => x.Name)
                .Filter(x => x.Active).EqualTo(x => x.Active)
                .OrderBy(x => x.Name)
                .ThenByDescending(x => x.Count);
        }
    }

    private class MissingKeyQueryConfiguration : QueryConfiguration<TestQueryModel, TestQueryFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<TestQueryModel, TestQueryFilter> query)
        {
        }
    }

    private class KeyOnlyQueryConfiguration : QueryConfiguration<TestQueryModel, TestQueryFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<TestQueryModel, TestQueryFilter> query)
        {
            query.Key(x => x.Id);
        }
    }

    private class DuplicateFilterQueryConfiguration : QueryConfiguration<TestQueryModel, TestQueryFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<TestQueryModel, TestQueryFilter> query)
        {
            query.Key(x => x.Id)
                .Filter(x => x.Name).EqualTo(x => x.Name)
                .Filter(x => x.Name).EqualTo(x => x.Description);
        }
    }

    private class IncompatibleTypeQueryConfiguration : QueryConfiguration<TestQueryModel, TestQueryFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<TestQueryModel, TestQueryFilter> query)
        {
            query.Key(x => x.Id)
                .Filter(x => x.UntypedName).EqualTo(x => x.Name);
        }
    }
}
