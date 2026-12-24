using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using CascadeEsdm.SharedKernel.Querying;
using CascadeEsdm.SharedKernel.Validation;
using FluentAssertions;

namespace CascadeEsdm.SharedKernel.UnitTests.Querying;

public class QueryingValueObjectTests
{
    [Fact]
    public void PagedResultContainer_PreservesValueAndConvertsToString()
    {
        var container = new PagedResultContainer("orders");

        container.Value.Should().Be("orders");
        string value = container;
        value.Should().Be("orders");
    }

    [Fact]
    public void IndexedPageResult_WithValidValues_CalculatesPageCount()
    {
        var result = new IndexedPageResult<string>(["one", "two"], 5, 1, 2);

        result.Page.Should().Equal("one", "two");
        result.TotalCount.Should().Be(5);
        result.PageIndex.Should().Be(1);
        result.PageSize.Should().Be(2);
        result.PageCount.Should().Be(3);
    }

    [Fact]
    public void IndexedPageResult_WithNoResults_HasNoPages()
    {
        var result = new IndexedPageResult<string>([], 0, 0, 10);

        result.PageCount.Should().Be(0);
    }

    [Fact]
    public void IndexedPageResult_RejectsNonPositivePageSize()
    {
        var act = () => new IndexedPageResult<string>([], 0, 0, 0);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("pageSize");
    }

    [Fact]
    public void IndexedPageResult_RejectsNegativePageIndex()
    {
        var act = () => new IndexedPageResult<string>([], 0, -1, 10);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("pageIndex");
    }

    [Fact]
    public void IndexedPageResult_RejectsNegativeTotalCount()
    {
        var act = () => new IndexedPageResult<string>([], -1, 0, 10);

        act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("totalCount");
    }

    [Fact]
    public void IndexedPageResult_RejectsNullPage()
    {
        var act = () => new IndexedPageResult<string>(null!, 0, 0, 10);

        act.Should().Throw<ArgumentNullException>().WithParameterName("page");
    }

    [Fact]
    public void ValidationPatterns_IsGuid_AcceptsGuidTextAndRejectsOtherText()
    {
        ValidationPatterns.IsGuid(Guid.NewGuid().ToString()).Should().BeTrue();
        ValidationPatterns.IsGuid("not-a-guid").Should().BeFalse();
    }

    [Fact]
    public void PageContinuationToken_PreservesValueAndConvertsToNullableString()
    {
        var token = new PageContinuationToken("next");

        token.Value.Should().Be("next");
        string? value = token;
        value.Should().Be("next");
    }

    [Fact]
    public void PageContinuationToken_AllowsNullValue()
    {
        var token = new PageContinuationToken(null);

        token.Value.Should().BeNull();
        string? value = token;
        value.Should().BeNull();
    }

    [Fact]
    public void PageQuery_Copy_PreservesPagingOptionsAndReplacesQuery()
    {
        var original = new PageQuery("original", 25, "token", "name", true, true);

        var copy = original.Copy("replacement");

        copy.Query.Should().Be("replacement");
        copy.PageSize.Should().Be(25);
        copy.ContinuationToken.Should().Be("token");
        copy.OrderBy.Should().Be("name");
        copy.Descending.Should().BeTrue();
        copy.Deleted.Should().BeTrue();
    }

    [Fact]
    public void TableNameAttribute_CanStoreConfiguredName()
    {
        var attribute = new TableNameAttribute { Name = "orders" };

        attribute.Name.Should().Be("orders");
    }
}
