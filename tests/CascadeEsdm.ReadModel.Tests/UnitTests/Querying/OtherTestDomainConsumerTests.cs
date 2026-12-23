using CascadeEsdm.OtherTestDomain.Reading.Monsters;
using CascadeEsdm.ReadModel.Composition;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.SharedKernel.Querying;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Querying;

public class OtherTestDomainConsumerTests
{
    [Fact]
    public async Task NonFriendConsumer_WhenComposed_QueriesAndTranslatesCustomStorageModel()
    {
        var storage = CreateStorage();
        await using var provider = CreateProvider(storage);
        using var scope = provider.CreateScope();
        var handler = CreateHandler(scope.ServiceProvider);

        var result = await handler.GetPageAsync(new MonsterFilter { Search = "hydra" });

        result.Page.Should().ContainSingle().Which.Name.Should().Be("Hydra");
        result.NotificationGroup.Should().Be(new ViewScope("monsterlistitem").AsNotificationGroup());
        storage.LastScope.Should().Be(new ViewScope("monsterlistitem"));
        storage.LastCompiledQuery.Should().NotBeNull();
        storage.LastCompiledQuery!.ModelType.Should().Be(typeof(MonsterListItem));
        storage.LastCompiledQuery.Predicate.Should().BeOfType<QueryComparison>()
            .Which.Should().Match<QueryComparison>(comparison =>
                comparison.PropertyPath == nameof(MonsterListItem.Name) &&
                comparison.Operator == QueryPredicateOperator.StringContains &&
                comparison.ValueType == typeof(string) &&
                (string?)comparison.Value == "hydra");
    }

    [Fact]
    public async Task NonFriendConsumer_WhenContinuouslyPaging_UsesOpaqueTokensAndRejectsForeignTokens()
    {
        var storage = CreateStorage();
        await using var provider = CreateProvider(storage);
        using var scope = provider.CreateScope();
        var handler = CreateHandler(scope.ServiceProvider);

        var first = await handler.GetPageAsync(new MonsterFilter { PageSize = 2 });
        var second = await handler.GetPageAsync(new MonsterFilter
        {
            PageSize = 2,
            ContinuationToken = first.ContinuationToken.Value
        });
        var act = () => handler.GetPageAsync(new MonsterFilter { PageSize = 2, ContinuationToken = "foreign" });

        first.Page.Should().HaveCount(2);
        first.ContinuationToken.Value.Should().NotBeNull();
        second.Page.Should().ContainSingle();
        second.ContinuationToken.Value.Should().BeNull();
        await act.Should().ThrowAsync<QueryValidationException>().WithMessage("*continuation token*");
    }

    [Fact]
    public async Task NonFriendConsumer_WhenSingleMisses_CarriesCustomNotificationGroupWithNullPayload()
    {
        var storage = CreateStorage();
        await using var provider = CreateProvider(storage);
        using var scope = provider.CreateScope();
        var handler = CreateHandler(scope.ServiceProvider);

        var result = await handler.GetSingleAsync(new MonsterQuery(Guid.NewGuid()));

        result.Result.Should().BeNull();
        result.Should().BeOfType<NotifyingSingleResult<MonsterListItem>>()
            .Which.NotificationGroup.Should().Be(new ViewScope("monsterlistitem").AsNotificationGroup());
    }

    [Fact]
    public async Task NonFriendConsumer_WhenSingleHits_TranslatesStorageRowToDto()
    {
        var storage = CreateStorage();
        await using var provider = CreateProvider(storage);
        using var scope = provider.CreateScope();
        var handler = CreateHandler(scope.ServiceProvider);
        var row = CreateRows()[0];

        var result = await handler.GetSingleAsync(new MonsterQuery(row.Id));

        result.Result.Should().NotBeNull();
        result.Result!.Id.Should().Be(row.Id);
        result.Result.Name.Should().Be(row.Title);
        result.Result.Scariness.Should().Be(row.Scariness);
    }

    private static IQueryHandler<MonsterListItem, MonsterFilter, MonsterQuery,
        NotifyingPageResult<MonsterListItem>> CreateHandler(IServiceProvider services)
    {
        return services.GetRequiredService<IQueryHandler<MonsterListItem, MonsterFilter, MonsterQuery,
            NotifyingPageResult<MonsterListItem>>>();
    }

    private static ServiceProvider CreateProvider(InMemoryMonsterQueryStorage storage)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IQueryStorage<MonsterStorageRow>>(storage);
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(_ => { })
            .WithReadModel(read => read
                .UsingQuerying(querying => querying
                    .AddQuery<MonsterListItem, MonsterFilter, MonsterQuery, NotifyingPageResult<MonsterListItem>,
                        MonsterStorageRow, MonsterQueryConfiguration>(registration => registration
                        .WithNotifications()
                        .WithNotificationGroupResolver<MonsterNotificationGroupResolver>()
                        .WithTranslator<MonsterStorageRow, MonsterStorageTranslator>()))));
        return services.BuildServiceProvider();
    }

    private static InMemoryMonsterQueryStorage CreateStorage()
    {
        return new InMemoryMonsterQueryStorage(CreateRows());
    }

    private static IReadOnlyList<MonsterStorageRow> CreateRows()
    {
        return
        [
            new MonsterStorageRow
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000101"),
                Title = "Hydra",
                Scariness = 9,
                Tags = ["many-headed"]
            },
            new MonsterStorageRow
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000102"),
                Title = "Dragon",
                Scariness = 8,
                Tags = ["fire"]
            },
            new MonsterStorageRow
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000103"),
                Title = "Goblin",
                Scariness = 2,
                Tags = ["small"]
            }
        ];
    }
}
