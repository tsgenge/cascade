using CascadeEsdm.Contracts.ValueObjects;

namespace CascadeEsdm.SharedKernel.Aggregates;

public static class AggregateRootExtensions
{
    public static Subject ToSubject(this IAggregateRoot aggregate)
    {
        return ToSubject(aggregate, aggregate.Id, null);
    }

    public static Subject ToSubject(this IAggregateRoot aggregate, Guid explicitId)
    {
        return ToSubject(aggregate, explicitId, null);
    }

    public static Subject ToSubject(this IAggregateRoot aggregate, Guid explicitId, Guid? parentId)
    {
        return new Subject(explicitId, aggregate.GetType().Name, parentId);
    }
}
