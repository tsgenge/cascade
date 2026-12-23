using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.ReadModel.Projecting.Configuration;
using CascadeEsdm.ReadModel.Views;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests.Querying;

[PartitionFormat("conformance")]
public class ProviderConformanceView : IView
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public DateTimeOffset Created { get; set; }
    public DateTimeOffset Modified { get; set; }
    public IList<string> ClientPermissions { get; set; } = new List<string>();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int Count { get; set; }
    public int? OptionalCount { get; set; }
    public decimal Amount { get; set; }
    public bool Active { get; set; }
    public Guid RelatedId { get; set; }
    public Guid AlternateKey { get; set; }
    public string[] Tags { get; set; } = [];
}

public sealed record ProviderConformanceItemAdded(
    Guid Id,
    Guid AlternateKey,
    string Name,
    string Description,
    int Count,
    int? OptionalCount,
    decimal Amount,
    bool Active,
    Guid RelatedId,
    string[] Tags) : IDomainEvent;

public sealed class ProviderConformanceViewConfiguration : ViewProfileConfiguration<ProviderConformanceView>
{
    protected override void Configure(ViewEventBuilder<ProviderConformanceView> builder)
    {
        var config = builder.UsesStaticPartitionKey();
        config.For<ProviderConformanceItemAdded>()
            .UsingRowLocator((e, _) => new(nameof(ProviderConformanceView.Id), e.Id))
            .AddsNewRow((e, _) => e.Id);
    }
}


public class ProviderConformanceFilter : IIndexedPageFilter
{
    public AuthenticatedContext SecurityContext { get; set; } = AuthenticatedContext.Empty;
    public Guid? ParentId { get; set; }
    public int PageIndex { get; set; }
    public int PageSize { get; set; } = 10;
    public string? Name { get; set; }
    public string? Search { get; set; }
    public string? Tag { get; set; }
    public QueryRange<int>? CountRange { get; set; }
    public QueryRange<int?>? OptionalCountRange { get; set; }
    public QueryPattern? NamePattern { get; set; }
    public bool? Active { get; set; }
}

public class ProviderConformanceContinuousFilter : IContinuousPageFilter
{
    public AuthenticatedContext SecurityContext { get; set; } = AuthenticatedContext.Empty;
    public Guid? ParentId { get; set; }
    public int PageSize { get; set; } = 10;
    public string? ContinuationToken { get; set; }
    public string? Name { get; set; }
    public string? Search { get; set; }
    public string? Tag { get; set; }
    public QueryRange<int>? CountRange { get; set; }
    public QueryRange<int?>? OptionalCountRange { get; set; }
    public QueryPattern? NamePattern { get; set; }
    public bool? Active { get; set; }
}

public sealed class ProviderConformanceSingleQuery : ISingleQuery
{
    public ProviderConformanceSingleQuery(Guid id)
    {
        Id = id;
    }

    public Guid Id { get; }
    public AuthenticatedContext SecurityContext { get; set; } = AuthenticatedContext.Empty;
    public Guid? ParentId { get; set; }
}

public sealed class ProviderConformanceQueryConfiguration
    : QueryConfiguration<ProviderConformanceView, ProviderConformanceFilter>
{
    protected override void Configure(QueryConfigurationBuilder<ProviderConformanceView, ProviderConformanceFilter> query)
    {
        query.Key(x => x.Id)
            .Filter(x => x.Name).EqualTo(x => x.Name)
            .Filter(x => x.Search).StringContainsIn(x => x.Description, x => x.Name)
            .Filter(x => x.Tag).ArrayContainsIn(x => x.Tags)
            .Filter(x => x.CountRange).RangeOf(x => x.Count)
            .Filter(x => x.OptionalCountRange).RangeOf(x => x.OptionalCount)
            .Filter(x => x.NamePattern).PatternIn(x => x.Name)
            .Filter(x => x.Active).EqualTo(x => x.Active)
            .OrderBy(x => x.Name);
    }
}

public sealed class ProviderConformanceContinuousQueryConfiguration
    : QueryConfiguration<ProviderConformanceView, ProviderConformanceContinuousFilter>
{
    protected override void Configure(QueryConfigurationBuilder<ProviderConformanceView, ProviderConformanceContinuousFilter> query)
    {
        query.Key(x => x.Id)
            .Filter(x => x.Name).EqualTo(x => x.Name)
            .Filter(x => x.Search).StringContainsIn(x => x.Description, x => x.Name)
            .Filter(x => x.Tag).ArrayContainsIn(x => x.Tags)
            .Filter(x => x.CountRange).RangeOf(x => x.Count)
            .Filter(x => x.OptionalCountRange).RangeOf(x => x.OptionalCount)
            .Filter(x => x.NamePattern).PatternIn(x => x.Name)
            .Filter(x => x.Active).EqualTo(x => x.Active)
            .OrderBy(x => x.Name);
    }
}

public static class ProviderConformanceRows
{
    public static readonly Guid SharedRelatedId = Guid.Parse("4d47f8ed-18a5-4c37-956d-767a04bf2610");

    public static IReadOnlyList<ProviderConformanceView> Create()
    {
        return
        [
            new ProviderConformanceView
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000001"),
                AlternateKey = Guid.Parse("10000000-0000-0000-0000-000000000001"),
                Name = "Alpha",
                Description = "The MixedCase Alpha description",
                Count = 1,
                OptionalCount = 1,
                Amount = 99999.0000000001m,
                Active = true,
                RelatedId = SharedRelatedId,
                Tags = ["red", "small"]
            },
            new ProviderConformanceView
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000002"),
                AlternateKey = Guid.Parse("10000000-0000-0000-0000-000000000002"),
                Name = "alpha",
                Description = "lower alpha description",
                Count = 2,
                OptionalCount = 2,
                Amount = 99999.0000000002m,
                Active = false,
                RelatedId = Guid.Parse("58d6899f-d86a-4cd6-88dd-6a4b21111111"),
                Tags = ["blue", "small"]
            },
            new ProviderConformanceView
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000003"),
                AlternateKey = Guid.Parse("10000000-0000-0000-0000-000000000003"),
                Name = "Beta",
                Description = "contains MIXEDCASE inside",
                Count = 5,
                OptionalCount = 5,
                Amount = 5.5m,
                Active = true,
                RelatedId = SharedRelatedId,
                Tags = ["red", "large"]
            },
            new ProviderConformanceView
            {
                Id = Guid.Parse("00000000-0000-0000-0000-000000000004"),
                AlternateKey = Guid.Parse("10000000-0000-0000-0000-000000000004"),
                Name = "Gamma",
                Description = "plain description",
                Count = 9,
                OptionalCount = 9,
                Amount = 9.75m,
                Active = false,
                RelatedId = Guid.Parse("58d6899f-d86a-4cd6-88dd-6a4b22222222"),
                Tags = ["green"]
            }
        ];
    }
}

public static class ProviderConformanceScope
{
    public static readonly CascadeEsdm.ReadModel.ValueObjects.ViewScope Value =
        new("conformance-providerconformanceview");
}
