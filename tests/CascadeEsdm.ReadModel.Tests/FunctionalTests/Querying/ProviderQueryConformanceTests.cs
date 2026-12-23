using CascadeEsdm.ReadModel.Querying;
using FluentAssertions;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests.Querying;

public abstract class ProviderQueryConformanceTests
{
    protected abstract Task<IQueryStorage<ProviderConformanceView>> CreateStorageAsync();

    [Fact]
    public async Task Provider_DeclaresExactlyOnePagingCapability()
    {
        var storage = await CreateStorageAsync();

        storage.Capabilities.ContinuousPaging.Should().NotBe(storage.Capabilities.IndexedPaging);
    }

    [Fact]
    public async Task Provider_WhenProjectionRowsSaved_SupportsSingleHitAndMiss()
    {
        var storage = await CreateStorageAsync();
        var rows = ProviderConformanceRows.Create();

        var hit = await storage.GetSingleAsync(CreateQuery(null), rows[0].Id, ProviderConformanceScope.Value);
        var miss = await storage.GetSingleAsync(CreateQuery(null), Guid.NewGuid(), ProviderConformanceScope.Value);

        hit.Should().NotBeNull();
        hit!.Name.Should().Be(rows[0].Name);
        hit.Tags.Should().Equal(rows[0].Tags);
        miss.Should().BeNull();
    }

    [Fact]
    public async Task Provider_WhenFiltered_AppliesTypedOperatorsOrderingAndBooleanStructure()
    {
        var storage = await CreateStorageAsync();
        var predicate = CreateOperatorPredicate();

        var page = await GetPageAsync(storage, CreateQuery(predicate), pageIndex: 0, pageSize: 10);

        page.Items.Select(row => row.Name).Should().Equal("Alpha", "Beta");
        if (page.TotalCount.HasValue)
            page.TotalCount.Should().Be(2);
    }

    [Fact]
    public async Task Provider_StringEqualityIsCaseSensitive()
    {
        var storage = await CreateStorageAsync();
        var lowerQuery = CreateQuery(new QueryComparison(nameof(ProviderConformanceView.Name),
            QueryPredicateOperator.Equal, "alpha", typeof(string)));
        var upperQuery = CreateQuery(new QueryComparison(nameof(ProviderConformanceView.Name),
            QueryPredicateOperator.Equal, "Alpha", typeof(string)));

        var lower = await GetPageAsync(storage, lowerQuery, 0, 10);
        var upper = await GetPageAsync(storage, upperQuery, 0, 10);

        lower.Items.Should().ContainSingle().Which.Name.Should().Be("alpha");
        upper.Items.Should().ContainSingle().Which.Name.Should().Be("Alpha");
    }

    [Fact]
    public async Task Provider_StringContainmentIsCaseInsensitive()
    {
        var storage = await CreateStorageAsync();
        var query = CreateQuery(new QueryComparison(nameof(ProviderConformanceView.Description),
            QueryPredicateOperator.StringContains, "MIXEDCASE", typeof(string)));

        var page = await GetPageAsync(storage, query, 0, 10);

        page.Items.Select(row => row.Name).Should().Equal("Alpha", "Beta");
    }

    [Fact]
    public async Task Provider_AppliesTypedEqualityForNumbersBooleansAndGuids()
    {
        var storage = await CreateStorageAsync();

        var countPage = await GetPageAsync(storage, CreateQuery(new QueryComparison(
            nameof(ProviderConformanceView.Count), QueryPredicateOperator.Equal, 2, typeof(int))), 0, 10);
        var activePage = await GetPageAsync(storage, CreateQuery(new QueryComparison(
            nameof(ProviderConformanceView.Active), QueryPredicateOperator.Equal, false, typeof(bool))), 0, 10);
        var relatedPage = await GetPageAsync(storage, CreateQuery(new QueryComparison(
            nameof(ProviderConformanceView.RelatedId), QueryPredicateOperator.Equal,
            ProviderConformanceRows.SharedRelatedId, typeof(Guid))), 0, 10);

        countPage.Items.Select(row => row.Name).Should().Equal("alpha");
        activePage.Items.Select(row => row.Name).Should().Equal("Gamma", "alpha");
        relatedPage.Items.Select(row => row.Name).Should().Equal("Alpha", "Beta");
    }

    [Fact]
    public async Task Provider_DecimalEqualityAndRangeRemainDistinctAtDocumentedPrecision()
    {
        var storage = await CreateStorageAsync();
        var first = CreateQuery(new QueryComparison(nameof(ProviderConformanceView.Amount),
            QueryPredicateOperator.Equal, 99999.0000000001m, typeof(decimal)));
        var second = CreateQuery(new QueryComparison(nameof(ProviderConformanceView.Amount),
            QueryPredicateOperator.Equal, 99999.0000000002m, typeof(decimal)));
        var range = CreateQuery(new QueryComparison(nameof(ProviderConformanceView.Amount),
            QueryPredicateOperator.Range, QueryRange<decimal>.Between(99999.0000000001m, 99999.0000000002m),
            typeof(QueryRange<decimal>)));

        var firstPage = await GetPageAsync(storage, first, 0, 10);
        var secondPage = await GetPageAsync(storage, second, 0, 10);
        var rangePage = await GetPageAsync(storage, range, 0, 10);

        firstPage.Items.Select(row => row.Name).Should().Equal("Alpha");
        secondPage.Items.Select(row => row.Name).Should().Equal("alpha");
        rangePage.Items.Select(row => row.Name).Should().Equal("Alpha", "alpha");
    }

    [Fact]
    public async Task Provider_DecimalOrderingRemainsDistinctAtDocumentedPrecision()
    {
        var storage = await CreateStorageAsync();
        var query = CreateQuery(null, ordering:
        [
            new QuerySortField(nameof(ProviderConformanceView.Amount), QuerySortDirection.Ascending, typeof(decimal))
        ]);

        var page = await GetPageAsync(storage, query, 0, 10);

        page.Items.Select(row => row.Name).Should().Equal("Beta", "Gamma", "Alpha", "alpha");
        page.Items.Select(row => row.Amount).Should().Equal(5.5m, 9.75m, 99999.0000000001m, 99999.0000000002m);
    }

    [Fact]
    public async Task Provider_WhenDecimalIsOutsideCommonQueryPrecision_ThrowsValidationBeforeExecution()
    {
        var storage = await CreateStorageAsync();
        var excessiveScale = CreateQuery(new QueryComparison(nameof(ProviderConformanceView.Amount),
            QueryPredicateOperator.Equal, 1.00000000001m, typeof(decimal)));
        var excessiveDigits = CreateQuery(new QueryComparison(nameof(ProviderConformanceView.Amount),
            QueryPredicateOperator.Equal, 999999.0000000001m, typeof(decimal)));

        var scaleAct = () => GetPageAsync(storage, excessiveScale, 0, 10);
        var digitsAct = () => GetPageAsync(storage, excessiveDigits, 0, 10);

        await scaleAct.Should().ThrowAsync<QueryValidationException>().WithMessage("*at most 10 fractional digits*");
        await digitsAct.Should().ThrowAsync<QueryValidationException>().WithMessage("*15 total integer and fractional digits*");
    }

    [Fact]
    public async Task Provider_DefaultValuesArePredicatesRatherThanOmissions()
    {
        var storage = await CreateStorageAsync();

        var zeroCount = await GetPageAsync(storage, CreateQuery(new QueryComparison(
            nameof(ProviderConformanceView.Count), QueryPredicateOperator.Equal, 0, typeof(int))), 0, 10);
        var emptyName = await GetPageAsync(storage, CreateQuery(new QueryComparison(
            nameof(ProviderConformanceView.Name), QueryPredicateOperator.Equal, string.Empty, typeof(string))), 0, 10);
        var falseActive = await GetPageAsync(storage, CreateQuery(new QueryComparison(
            nameof(ProviderConformanceView.Active), QueryPredicateOperator.Equal, false, typeof(bool))), 0, 10);

        zeroCount.Items.Should().BeEmpty();
        emptyName.Items.Should().BeEmpty();
        falseActive.Items.Select(row => row.Name).Should().Equal("Gamma", "alpha");
    }

    [Fact]
    public async Task Provider_ArrayContainmentUsesExactSuppliedValue()
    {
        var storage = await CreateStorageAsync();

        var exact = await GetPageAsync(storage, CreateQuery(new QueryComparison(
            nameof(ProviderConformanceView.Tags), QueryPredicateOperator.ArrayContains, "red", typeof(string))), 0, 10);
        var differentCase = await GetPageAsync(storage, CreateQuery(new QueryComparison(
            nameof(ProviderConformanceView.Tags), QueryPredicateOperator.ArrayContains, "RED", typeof(string))), 0, 10);

        exact.Items.Select(row => row.Name).Should().Equal("Alpha", "Beta");
        differentCase.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Provider_PatternMatchingHonoursCaseSensitivity()
    {
        var storage = await CreateStorageAsync();
        var sensitive = CreateQuery(new QueryComparison(nameof(ProviderConformanceView.Name),
            QueryPredicateOperator.Pattern, QueryPattern.CaseSensitiveMatch("^alpha$"), typeof(QueryPattern)));
        var insensitive = CreateQuery(new QueryComparison(nameof(ProviderConformanceView.Name),
            QueryPredicateOperator.Pattern, QueryPattern.CaseInsensitiveMatch("^alpha$"), typeof(QueryPattern)));

        var sensitivePage = await GetPageAsync(storage, sensitive, 0, 10);
        var insensitivePage = await GetPageAsync(storage, insensitive, 0, 10);

        sensitivePage.Items.Select(row => row.Name).Should().Equal("alpha");
        insensitivePage.Items.Select(row => row.Name).Should().Equal("Alpha", "alpha");
    }

    [Fact]
    public async Task Provider_RangeBoundariesAreInclusiveAndOpenEndsAreSupported()
    {
        var storage = await CreateStorageAsync();
        var fromFive = CreateQuery(new QueryComparison(nameof(ProviderConformanceView.Count),
            QueryPredicateOperator.Range, QueryRange<int>.From(5), typeof(QueryRange<int>)));
        var upToTwo = CreateQuery(new QueryComparison(nameof(ProviderConformanceView.Count),
            QueryPredicateOperator.Range, QueryRange<int>.UpTo(2), typeof(QueryRange<int>)));

        var upper = await GetPageAsync(storage, fromFive, 0, 10);
        var lower = await GetPageAsync(storage, upToTwo, 0, 10);

        upper.Items.Select(row => row.Name).Should().Equal("Beta", "Gamma");
        lower.Items.Select(row => row.Name).Should().Equal("Alpha", "alpha");
    }

    [Fact]
    public async Task Provider_WhenScopeDoesNotMatch_ReturnsNoRowsOrSingleResult()
    {
        var storage = await CreateStorageAsync();
        var wrongScope = new CascadeEsdm.ReadModel.ValueObjects.ViewScope("wrong-scope");
        var query = CreateQuery(null);

        var miss = await storage.GetSingleAsync(query, ProviderConformanceRows.Create()[0].Id, wrongScope);
        IReadOnlyList<ProviderConformanceView> page;
        if (storage.Capabilities.IndexedPaging) {
            page = (await storage.GetIndexedPageAsync(query, wrongScope, new IndexedQueryPageRequest(0, 10))).Items;
        }
        else {
            page = (await storage.GetContinuousPageAsync(query, wrongScope, new ContinuousQueryPageRequest(10, null))).Items;
        }

        miss.Should().BeNull();
        page.Should().BeEmpty();
    }

    [Fact]
    public async Task Provider_WhenLogicalKeyDiffersFromRowId_SingleUsesConfiguredKey()
    {
        var storage = await CreateStorageAsync();
        var expected = ProviderConformanceRows.Create()[1];
        var query = CreateQuery(null, nameof(ProviderConformanceView.AlternateKey));

        var hit = await storage.GetSingleAsync(query, expected.AlternateKey, ProviderConformanceScope.Value);

        hit.Should().NotBeNull();
        hit!.Id.Should().Be(expected.Id);
        hit.AlternateKey.Should().Be(expected.AlternateKey);
    }

    [Fact]
    public async Task Provider_MaterialisesProjectionGeneratedViewMetadata()
    {
        var storage = await CreateStorageAsync();
        var expected = ProviderConformanceRows.Create()[0];

        var hit = await storage.GetSingleAsync(CreateQuery(null), expected.Id, ProviderConformanceScope.Value);

        hit.Should().NotBeNull();
        hit!.Id.Should().Be(expected.Id);
        hit.Created.Should().NotBe(default(DateTimeOffset));
        hit.Modified.Should().NotBe(default(DateTimeOffset));
        hit.ClientPermissions.Should().NotBeNull();
    }

    [Fact]
    public async Task Provider_WhenPaging_ReturnsDeterministicPagesAndTerminalMetadata()
    {
        var storage = await CreateStorageAsync();
        var query = CreateQuery(null);

        if (storage.Capabilities.IndexedPaging) {
            var first = await storage.GetIndexedPageAsync(query, ProviderConformanceScope.Value,
                new IndexedQueryPageRequest(0, 2));
            var second = await storage.GetIndexedPageAsync(query, ProviderConformanceScope.Value,
                new IndexedQueryPageRequest(1, 2));
            var outOfRange = await storage.GetIndexedPageAsync(query, ProviderConformanceScope.Value,
                new IndexedQueryPageRequest(4, 2));

            first.TotalCount.Should().Be(4);
            first.Items.Select(row => row.Name).Should().Equal("Alpha", "Beta");
            second.TotalCount.Should().Be(4);
            second.Items.Select(row => row.Name).Should().Equal("Gamma", "alpha");
            outOfRange.TotalCount.Should().Be(4);
            outOfRange.Items.Should().BeEmpty();
            return;
        }

        var firstContinuous = await storage.GetContinuousPageAsync(query, ProviderConformanceScope.Value,
            new ContinuousQueryPageRequest(2, null));
        var secondContinuous = await storage.GetContinuousPageAsync(query, ProviderConformanceScope.Value,
            new ContinuousQueryPageRequest(2, firstContinuous.ContinuationToken));

        firstContinuous.Items.Select(row => row.Name).Should().Equal("Alpha", "Beta");
        firstContinuous.ContinuationToken.Should().NotBeNull();
        secondContinuous.Items.Select(row => row.Name).Should().Equal("Gamma", "alpha");
        secondContinuous.ContinuationToken.Should().BeNull();

        var invalid = () => storage.GetContinuousPageAsync(query, ProviderConformanceScope.Value,
            new ContinuousQueryPageRequest(2, "foreign-token"));
        await invalid.Should().ThrowAsync<QueryValidationException>().WithMessage("*continuation token*");
    }

    private static async Task<(IReadOnlyList<ProviderConformanceView> Items, int? TotalCount)> GetPageAsync(
        IQueryStorage<ProviderConformanceView> storage, CompiledQuery query, int pageIndex, int pageSize)
    {
        if (storage.Capabilities.IndexedPaging) {
            var indexed = await storage.GetIndexedPageAsync(query, ProviderConformanceScope.Value,
                new IndexedQueryPageRequest(pageIndex, pageSize));
            return (indexed.Items, indexed.TotalCount);
        }

        var continuous = await storage.GetContinuousPageAsync(query, ProviderConformanceScope.Value,
            new ContinuousQueryPageRequest(pageSize, null));
        return (continuous.Items, null);
    }

    private static QueryPredicate CreateOperatorPredicate()
    {
        return new AndQueryPredicate([
            new QueryComparison(nameof(ProviderConformanceView.Active), QueryPredicateOperator.Equal, true, typeof(bool)),
            new QueryComparison(nameof(ProviderConformanceView.Count), QueryPredicateOperator.Range,
                QueryRange<int>.Between(1, 5), typeof(QueryRange<int>)),
            new OrQueryPredicate([
                new QueryComparison(nameof(ProviderConformanceView.Description), QueryPredicateOperator.StringContains,
                    "mixedcase", typeof(string)),
                new QueryComparison(nameof(ProviderConformanceView.Name), QueryPredicateOperator.StringContains,
                    "mixedcase", typeof(string))
            ]),
            new QueryComparison(nameof(ProviderConformanceView.Tags), QueryPredicateOperator.ArrayContains,
                "red", typeof(string)),
            new QueryComparison(nameof(ProviderConformanceView.Name), QueryPredicateOperator.Pattern,
                QueryPattern.CaseSensitiveMatch("^[A-Z][a-z]+$"), typeof(QueryPattern))
        ]);
    }

    private static CompiledQuery CreateQuery(QueryPredicate? predicate, string? keyPropertyPath = null,
        IReadOnlyList<QuerySortField>? ordering = null)
    {
        return new CompiledQuery(typeof(ProviderConformanceView), keyPropertyPath ?? nameof(ProviderConformanceView.Id), predicate,
            ordering ??
            [
                new QuerySortField(nameof(ProviderConformanceView.Name), QuerySortDirection.Ascending, typeof(string)),
                new QuerySortField(nameof(ProviderConformanceView.Id), QuerySortDirection.Ascending, typeof(Guid))
            ]);
    }
}
