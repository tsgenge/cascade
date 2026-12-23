using AutoMapper;
using CascadeEsdm.ReadModel.Projecting.Configuration;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.Contracts.Events;

namespace CascadeEsdm.ReadModel.Projecting;

/// <summary>
///     Persistence gateway used by the projector to load, save, and delete view rows
///     during projection.
/// </summary>
internal interface IViewProjectionStore<TView>
    where TView : IView
{
    Task<(IList<TView> Rows, ViewScope Scope)> GetRowsAsync(EventEnvelope @event);
    Task<IReadOnlyList<Projection<TView>>> DeleteAsync(EventEnvelope @event);
    Task SaveAsync(IEnumerable<TView> rows, EventEnvelope @event);
}

internal class ViewProjectionStore<TView> : IViewProjectionStore<TView>
    where TView : IView
{
    private readonly IMapper _mapper;
    private readonly IViewProjectionPersistence<TView> _persistence;
    private readonly IProjectionScopeResolver<TView> _scopeResolver;

    public ViewProjectionStore(IViewProjectionPersistence<TView> persistence, IMapper mapper,
        IProjectionScopeResolver<TView> scopeResolver)
    {
        _persistence = persistence ?? throw new ArgumentNullException(nameof(persistence));
        _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        _scopeResolver = scopeResolver ?? throw new ArgumentNullException(nameof(scopeResolver));
    }

    public async Task<(IList<TView> Rows, ViewScope Scope)> GetRowsAsync(EventEnvelope @event)
    {
        var scope = _scopeResolver.GetScope(@event);
        var rows = await _persistence.GetRowsAsync(new ProjectionRowQuery(
            typeof(TView), typeof(TView).Name, scope, GetSelection(@event)));

        return (rows.ToList(), scope);
    }

    public async Task<IReadOnlyList<Projection<TView>>> DeleteAsync(EventEnvelope @event)
    {
        var scope = _scopeResolver.GetScope(@event);
        var rows = await _persistence.DeleteRowsAsync(new ProjectionRowQuery(
            typeof(TView), typeof(TView).Name, scope, GetDeleteSelection(@event)));

        return rows
            .Select(view => new Projection<TView>(ProjectionEffect.Removed, view, scope))
            .ToList();
    }

    public async Task SaveAsync(IEnumerable<TView> rows, EventEnvelope @event)
    {
        var scope = _scopeResolver.GetScope(@event);
        await _persistence.SaveRowsAsync(rows.ToArray(), new ProjectionWriteContext(
            typeof(TView), typeof(TView).Name, scope, @event.Subject.Value));
    }

    private ProjectionRowSelection GetSelection(EventEnvelope @event)
    {
        var rowLocator = GetRowLocator(@event);
        if (rowLocator == null)
            return new ProjectionSourceSelection(@event.Subject.Value);

        return new ProjectionPropertySelection(rowLocator.PropertySelector.Key,
            rowLocator.PropertySelector.Value, rowLocator.Operation);
    }

    private ProjectionRowSelection GetDeleteSelection(EventEnvelope @event)
    {
        var rowLocator = GetRowLocator(@event)
                         ?? throw new ArgumentNullException(nameof(@event),
                             $"The delete mapping for event {@event.Event.GetType().Name} did not have a RowLocator defined.");

        return new ProjectionPropertySelection(rowLocator.PropertySelector.Key,
            rowLocator.PropertySelector.Value, rowLocator.Operation);
    }

    private RowLocator<TView>? GetRowLocator(EventEnvelope @event)
    {
        try {
            return _mapper.Map<RowLocator<TView>>(@event.Event, o => o.State = @event);
        }
        catch (AutoMapperMappingException) {
            return null;
        }
    }
}
