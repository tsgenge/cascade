using CascadeEsdm.ReadModel.Composition;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.Tests.FunctionalTests.Environment;
using CascadeEsdm.ReadModel.ValueObjects;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests.Querying;

public class SqlServerQueryHandlerIntegrationTests : IClassFixture<SqlServer2025ContainerFixture>
{
    private readonly SqlServer2025ContainerFixture _fixture;

    public SqlServerQueryHandlerIntegrationTests(SqlServer2025ContainerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task QueryHandler_WhenComposed_ExecutesFluentFilterAgainstProjectedRows()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<IViewQueryHandler<ProviderConformanceView,
            ProviderConformanceFilter, ProviderConformanceSingleQuery, NotifyingIndexedPageResult<ProviderConformanceView>>>();

        var result = await handler.GetPageAsync(new ProviderConformanceFilter
        {
            Active = true,
            CountRange = QueryRange<int>.Between(1, 5),
            Search = "mixedcase",
            Tag = "red",
            NamePattern = QueryPattern.CaseSensitiveMatch("^[A-Z][a-z]+$"),
            PageIndex = 1,
            PageSize = 1
        });

        result.TotalCount.Should().Be(2);
        result.Page.Should().ContainSingle().Which.Name.Should().Be("Beta");
        result.NotificationGroup.Should().Be(ProviderConformanceScope.Value.AsNotificationGroup());
    }

    [Fact]
    public async Task QueryHandler_WhenNullableRangeBoundariesAreNull_TreatsThemAsOpenAndOmitsEmptyRanges()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<IViewQueryHandler<ProviderConformanceView,
            ProviderConformanceFilter, ProviderConformanceSingleQuery, NotifyingIndexedPageResult<ProviderConformanceView>>>();

        var upperOnly = await handler.GetPageAsync(new ProviderConformanceFilter
        {
            OptionalCountRange = QueryRange<int?>.Between(null, 2),
            PageSize = 10
        });
        var lowerOnly = await handler.GetPageAsync(new ProviderConformanceFilter
        {
            OptionalCountRange = QueryRange<int?>.Between(5, null),
            PageSize = 10
        });
        var emptyRange = await handler.GetPageAsync(new ProviderConformanceFilter
        {
            OptionalCountRange = QueryRange<int?>.Between(null, null),
            PageSize = 10
        });

        upperOnly.Page.Select(row => row.Name).Should().Equal("Alpha", "alpha");
        lowerOnly.Page.Select(row => row.Name).Should().Equal("Beta", "Gamma");
        emptyRange.TotalCount.Should().Be(4);
        emptyRange.Page.Select(row => row.Name).Should().Equal("Alpha", "Beta", "Gamma", "alpha");
    }

    [Fact]
    public async Task QueryHandler_WhenSingleMisses_ReturnsNullPayloadAndNotificationGroup()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<IViewQueryHandler<ProviderConformanceView,
            ProviderConformanceFilter, ProviderConformanceSingleQuery, NotifyingIndexedPageResult<ProviderConformanceView>>>();

        var result = await handler.GetSingleAsync(new ProviderConformanceSingleQuery(Guid.NewGuid()));

        result.Result.Should().BeNull();
        result.Should().BeOfType<NotifyingSingleResult<ProviderConformanceView>>()
            .Which.NotificationGroup.Should().Be(ProviderConformanceScope.Value.AsNotificationGroup());
    }

    [Fact]
    public async Task QueryHandler_WhenSingleHits_ReturnsProjectedView()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<IViewQueryHandler<ProviderConformanceView,
            ProviderConformanceFilter, ProviderConformanceSingleQuery, NotifyingIndexedPageResult<ProviderConformanceView>>>();
        var expected = ProviderConformanceRows.Create()[0];

        var result = await handler.GetSingleAsync(new ProviderConformanceSingleQuery(expected.Id));

        result.Result.Should().NotBeNull();
        result.Result!.Id.Should().Be(expected.Id);
        result.Result.Name.Should().Be(expected.Name);
        result.Result.Tags.Should().Equal(expected.Tags);
    }

    private ServiceProvider CreateProvider()
    {
        var services = new ServiceCollection();
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infrastructure => infrastructure
                .UsingSqlServerStorage(sql => sql.WithConnectionString(_fixture.ConnectionString)))
            .WithReadModel(read => read
                .UsingQuerying(querying => querying
                    .AddViewQuery<ProviderConformanceView, ProviderConformanceFilter, ProviderConformanceSingleQuery,
                        NotifyingIndexedPageResult<ProviderConformanceView>, ProviderConformanceQueryConfiguration>(
                        registration => registration.WithNotifications()))));
        return services.BuildServiceProvider();
    }
}
