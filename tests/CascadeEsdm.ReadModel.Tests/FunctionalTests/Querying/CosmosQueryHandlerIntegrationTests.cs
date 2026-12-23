using CascadeEsdm.ReadModel.Composition;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.Tests.FunctionalTests.Environment;
using CascadeEsdm.ReadModel.ValueObjects;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests.Querying;

[Collection("Cosmos emulator")]
public class CosmosQueryHandlerIntegrationTests
{
    private readonly CosmosContainerFixture _fixture;

    public CosmosQueryHandlerIntegrationTests(CosmosContainerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task QueryHandler_WhenComposed_ExecutesFluentFilterAgainstProjectedRows()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<IViewQueryHandler<ProviderConformanceView,
            ProviderConformanceContinuousFilter, ProviderConformanceSingleQuery, NotifyingPageResult<ProviderConformanceView>>>();

        var first = await handler.GetPageAsync(new ProviderConformanceContinuousFilter
        {
            Active = true,
            CountRange = QueryRange<int>.Between(1, 5),
            Search = "mixedcase",
            Tag = "red",
            NamePattern = QueryPattern.CaseSensitiveMatch("^[A-Z][a-z]+$"),
            PageSize = 1
        });
        var second = await handler.GetPageAsync(new ProviderConformanceContinuousFilter
        {
            Active = true,
            CountRange = QueryRange<int>.Between(1, 5),
            Search = "mixedcase",
            Tag = "red",
            NamePattern = QueryPattern.CaseSensitiveMatch("^[A-Z][a-z]+$"),
            PageSize = 1,
            ContinuationToken = first.ContinuationToken.Value
        });

        first.Page.Should().ContainSingle().Which.Name.Should().Be("Alpha");
        first.ContinuationToken.Value.Should().NotBeNull();
        second.Page.Should().ContainSingle().Which.Name.Should().Be("Beta");
        first.NotificationGroup.Should().Be(ProviderConformanceScope.Value.AsNotificationGroup());
    }

    [Fact]
    public async Task QueryHandler_WhenNullableRangeBoundariesAreNull_TreatsThemAsOpenAndOmitsEmptyRanges()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<IViewQueryHandler<ProviderConformanceView,
            ProviderConformanceContinuousFilter, ProviderConformanceSingleQuery, NotifyingPageResult<ProviderConformanceView>>>();

        var upperOnly = await handler.GetPageAsync(new ProviderConformanceContinuousFilter
        {
            OptionalCountRange = QueryRange<int?>.Between(null, 2),
            PageSize = 10
        });
        var lowerOnly = await handler.GetPageAsync(new ProviderConformanceContinuousFilter
        {
            OptionalCountRange = QueryRange<int?>.Between(5, null),
            PageSize = 10
        });
        var emptyRange = await handler.GetPageAsync(new ProviderConformanceContinuousFilter
        {
            OptionalCountRange = QueryRange<int?>.Between(null, null),
            PageSize = 10
        });

        upperOnly.Page.Select(row => row.Name).Should().Equal("Alpha", "alpha");
        lowerOnly.Page.Select(row => row.Name).Should().Equal("Beta", "Gamma");
        emptyRange.Page.Select(row => row.Name).Should().Equal("Alpha", "Beta", "Gamma", "alpha");
    }

    [Fact]
    public async Task QueryHandler_WhenSingleMisses_ReturnsNullPayloadAndNotificationGroup()
    {
        await using var provider = CreateProvider();
        using var scope = provider.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<IViewQueryHandler<ProviderConformanceView,
            ProviderConformanceContinuousFilter, ProviderConformanceSingleQuery, NotifyingPageResult<ProviderConformanceView>>>();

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
            ProviderConformanceContinuousFilter, ProviderConformanceSingleQuery, NotifyingPageResult<ProviderConformanceView>>>();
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
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infrastructure => infrastructure
                .UsingCosmosDbStorage(cosmos => cosmos
                    .WithConnectionString(_fixture.ConnectionString)
                    .WithDatabaseName(CosmosContainerFixture.DatabaseName)
                    .WithOptions(_fixture.ClientOptions)
                    .WithEventStreamContainer<ConformanceEventStreamContainer>()
                    .WithViewContainer<ConformanceViewContainer>()))
            .WithReadModel(read => read
                .UsingQuerying(querying => querying
                    .AddViewQuery<ProviderConformanceView, ProviderConformanceContinuousFilter, ProviderConformanceSingleQuery,
                        NotifyingPageResult<ProviderConformanceView>, ProviderConformanceContinuousQueryConfiguration>(
                        registration => registration.WithNotifications()))));
        return services.BuildServiceProvider();
    }
}
