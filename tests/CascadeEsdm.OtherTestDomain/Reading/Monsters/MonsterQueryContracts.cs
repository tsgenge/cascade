using CascadeEsdm.Contracts.Security;
using CascadeEsdm.ReadModel.Querying;

namespace CascadeEsdm.OtherTestDomain.Reading.Monsters;

public class MonsterFilter : IContinuousPageFilter
{
    public AuthenticatedContext SecurityContext { get; set; } = AuthenticatedContext.Empty;
    public Guid? ParentId { get; set; }
    public int PageSize { get; set; } = 10;
    public string? ContinuationToken { get; set; }
    public string? Search { get; set; }
    public int? MinimumScariness { get; set; }
}

public sealed class MonsterQuery : ISingleQuery
{
    public MonsterQuery(Guid id)
    {
        Id = id;
    }

    public Guid Id { get; }
    public AuthenticatedContext SecurityContext { get; set; } = AuthenticatedContext.Empty;
    public Guid? ParentId { get; set; }
}

public sealed class MonsterQueryConfiguration : QueryConfiguration<MonsterListItem, MonsterFilter>
{
    protected override void Configure(QueryConfigurationBuilder<MonsterListItem, MonsterFilter> query)
    {
        query.Key(x => x.Id)
            .Filter(x => x.Search).StringContainsIn(x => x.Name)
            .Filter(x => x.MinimumScariness).EqualTo(x => x.Scariness)
            .OrderBy(x => x.Name);
    }
}
