using AutoMapper;
using CascadeEsdm.ReadModel.Projecting.Configuration;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.Contracts.Events;

namespace CascadeEsdm.ReadModel.Projecting;

internal interface IProjectionScopeResolver<TView>
{
    ViewScope GetScope(EventEnvelope @event);
}

internal class ProjectionScopeResolver<TView> : ViewPartitionLocator<TView>, IProjectionScopeResolver<TView>
{
    private readonly IMapper _mapper;

    public ProjectionScopeResolver(IMapper mapper)
    {
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
    }

    public ViewScope GetScope(EventEnvelope @event)
    {
        return GetScope(@event.SecurityContext, () =>
        {
            var partitionKey = GetKeyForEnvelope(@event);
            if (partitionKey.Key.Equals(Guid.Empty))
                partitionKey = _mapper.Map<ExplicitPartitionKey<TView>>(@event.Event, o => o.State = @event);
            return partitionKey.ToString();
        });
    }

    private ExplicitPartitionKey<TView> GetKeyForEnvelope(EventEnvelope envelope)
    {
        try {
            return _mapper.Map<ExplicitPartitionKey<TView>>(envelope, o => o.State = envelope);
        }
        catch {
            return new ExplicitPartitionKey<TView>(Guid.Empty);
        }
    }
}
