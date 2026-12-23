using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;
using FluentAssertions;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Querying;

public class QueryConfigurationValidationTests
{
    [Fact]
    public void Key_WhenConfiguredTwice_ThrowsQueryConfigurationException()
    {
        var builder = new QueryConfigurationBuilder<ValidationModel, ValidationFilter>().Key(m => m.Id);

        var act = () => builder.Key(m => m.Id);

        act.Should().Throw<QueryConfigurationException>()
            .WithMessage("A logical key mapping has already been configured.");
    }

    [Fact]
    public void OrderingMethods_RegisterAscendingAndDescendingFields()
    {
        var template = new OrderingQueryConfiguration().Build();

        var compiled = template.Compile(new ValidationFilter());

        compiled.Ordering.Should().ContainInOrder(
            new QuerySortField(nameof(ValidationModel.Name), QuerySortDirection.Ascending, typeof(string)),
            new QuerySortField(nameof(ValidationModel.Count), QuerySortDirection.Descending, typeof(int)),
            new QuerySortField(nameof(ValidationModel.OptionalCount), QuerySortDirection.Ascending, typeof(int?)),
            new QuerySortField(nameof(ValidationModel.Active), QuerySortDirection.Descending, typeof(bool)));
    }

    [Fact]
    public void Ordering_WhenSamePropertyIsConfiguredTwice_ThrowsQueryConfigurationException()
    {
        var builder = new QueryConfigurationBuilder<ValidationModel, ValidationFilter>()
            .OrderBy(m => m.Name);

        var act = () => builder.ThenBy(m => m.Name);

        act.Should().Throw<QueryConfigurationException>()
            .WithMessage($"The ordering property '{nameof(ValidationModel.Name)}' has already been configured.");
    }

    [Fact]
    public void GetEffectiveOrdering_WhenLogicalKeyIsExplicitlyOrdered_ReturnsConfiguredOrdering()
    {
        var template = new KeyOrderedQueryConfiguration().Build();

        var compiled = template.Compile(new ValidationFilter());

        compiled.Ordering.Should().ContainSingle()
            .Which.Should().Be(new QuerySortField(nameof(ValidationModel.Id), QuerySortDirection.Descending, typeof(Guid)));
    }

    [Fact]
    public void StringContainsIn_WhenFilterValueIsNotString_ThrowsQueryConfigurationException()
    {
        var builder = new QueryConfigurationBuilder<ValidationModel, ValidationFilter>();

        var act = () => builder.Filter(f => f.Count).StringContainsIn(m => m.Name);

        act.Should().Throw<QueryConfigurationException>()
            .WithMessage($"The filter property '{nameof(ValidationFilter.Count)}' must be a string for string containment.");
    }

    [Fact]
    public void ArrayContainsIn_WhenCollectionElementIsIncompatible_ThrowsQueryConfigurationException()
    {
        var builder = new QueryConfigurationBuilder<ValidationModel, ValidationFilter>();

        var act = () => builder.Filter(f => f.Name).ArrayContainsIn(m => m.Numbers);

        act.Should().Throw<QueryConfigurationException>()
            .WithMessage("*not compatible with the collection element type*");
    }

    [Fact]
    public void RangeOf_WhenFilterValueIsNotMatchingRange_ThrowsQueryConfigurationException()
    {
        var builder = new QueryConfigurationBuilder<ValidationModel, ValidationFilter>();

        var act = () => builder.Filter(f => f.CountRange).RangeOf(m => m.Name);

        act.Should().Throw<QueryConfigurationException>()
            .WithMessage($"The filter property '{nameof(ValidationFilter.CountRange)}' must be QueryRange<String>*");
    }

    [Fact]
    public void PatternIn_WhenFilterValueIsNotQueryPattern_ThrowsQueryConfigurationException()
    {
        var builder = new QueryConfigurationBuilder<ValidationModel, ValidationFilter>();

        var act = () => builder.Filter(f => f.Name).PatternIn(m => m.Name);

        act.Should().Throw<QueryConfigurationException>()
            .WithMessage($"The filter property '{nameof(ValidationFilter.Name)}' must be a QueryPattern.");
    }

    [Fact]
    public void EqualTo_WhenSameModelPropertyIsMappedTwice_ThrowsQueryConfigurationException()
    {
        var builder = new QueryConfigurationBuilder<ValidationModel, ValidationFilter>();

        var act = () => builder.Filter(f => f.Name).EqualTo(m => m.Name, m => m.Name);

        act.Should().Throw<QueryConfigurationException>()
            .WithMessage($"The filter property '{nameof(ValidationFilter.Name)}' maps the same model property more than once.");
    }

    [Fact]
    public void GetPropertyPath_WhenExpressionIsNull_ThrowsArgumentNullException()
    {
        var act = () => QueryExpressionPath.GetPropertyPath(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("expression");
    }

    [Fact]
    public void GetPropertyPath_WhenMemberIsNotProperty_ThrowsQueryConfigurationException()
    {
        var act = () => QueryExpressionPath.GetPropertyPath((ValidationModel m) => m.Field);

        act.Should().Throw<QueryConfigurationException>()
            .WithMessage("Only model and filter property expressions are supported.");
    }

    [Fact]
    public void GetPropertyPath_WhenExpressionIsNotDirectPropertyAccess_ThrowsQueryConfigurationException()
    {
        var act = () => QueryExpressionPath.GetPropertyPath((ValidationModel m) => m.Id.ToString());

        act.Should().Throw<QueryConfigurationException>()
            .WithMessage("Only direct property access expressions are supported.");
    }

    [Fact]
    public void QueryPattern_WhenValueIsMissingOrTooLong_ThrowsArgumentException()
    {
        var missing = () => new QueryPattern("");
        var tooLong = () => new QueryPattern(new string('a', 8001));

        missing.Should().Throw<ArgumentException>().WithMessage("A pattern value is required.*");
        tooLong.Should().Throw<ArgumentException>().WithMessage("A pattern cannot exceed 8,000 UTF-8 bytes.*");
    }

    [Fact]
    public void QueryPattern_WhenRegexIsInvalid_WrapsRegexError()
    {
        var act = () => new QueryPattern("[");

        act.Should().Throw<ArgumentException>()
            .WithMessage("The pattern is invalid.*")
            .WithParameterName("value");
    }

    [Fact]
    public void Compile_WhenFilterIsNull_ThrowsArgumentNullException()
    {
        var template = new KeyOnlyValidationConfiguration().Build();

        var act = () => template.Compile(null!);

        act.Should().Throw<ArgumentNullException>().WithParameterName("filter");
    }

    [Fact]
    public void CompiledFilterMapping_ExposesFilterPropertyPath()
    {
        var mapping = new CompiledFilterMapping<ValidationFilter>("Name", _ => null,
            QueryPredicateOperator.Equal, ["Name"]);

        mapping.FilterPropertyPath.Should().Be("Name");
    }

    [Fact]
    public void CompiledQuery_WithExecutionContext_WhenScopeIsNull_ThrowsArgumentNullException()
    {
        var query = new CompiledQuery(typeof(ValidationModel), nameof(ValidationModel.Id), null, []);

        var act = () => query.WithExecutionContext(null!, null);

        act.Should().Throw<ArgumentNullException>().WithParameterName("scope");
    }

    public class ValidationModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
        public int? OptionalCount { get; set; }
        public bool Active { get; set; }
        public int[] Numbers { get; set; } = [];
#pragma warning disable CS0649
        public string? Field;
#pragma warning restore CS0649
    }

    public class ValidationFilter
    {
        public string? Name { get; set; }
        public int Count { get; set; }
        public QueryRange<int>? CountRange { get; set; }
    }

    private sealed class OrderingQueryConfiguration : QueryConfiguration<ValidationModel, ValidationFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<ValidationModel, ValidationFilter> query)
        {
            query.Key(m => m.Id)
        
                .OrderBy(m => m.Name)
                .OrderByDescending(m => m.Count)
                .ThenBy(m => m.OptionalCount)
                .ThenByDescending(m => m.Active);
        }
    }

    private sealed class KeyOrderedQueryConfiguration : QueryConfiguration<ValidationModel, ValidationFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<ValidationModel, ValidationFilter> query)
        {
            query.Key(m => m.Id).OrderByDescending(m => m.Id);
        }
    }

    private sealed class KeyOnlyValidationConfiguration : QueryConfiguration<ValidationModel, ValidationFilter>
    {
        protected override void Configure(QueryConfigurationBuilder<ValidationModel, ValidationFilter> query)
        {
            query.Key(m => m.Id);
        }
    }
}
