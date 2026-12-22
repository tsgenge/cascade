using AutoMapper;
using CascadeEsdm.Contracts.Events;
using CascadeEsdm.ReadModel.Views;

namespace CascadeEsdm.ReadModel.Projecting.Configuration;

public class ExplicitPartitionRowLocatorStrategy<TView, TEvent> : EventBuilder<TView, TEvent>
    where TView : IView
    where TEvent : IDomainEvent
{
    internal ExplicitPartitionRowLocatorStrategy(IMappingExpression<TEvent, TView> expression, Profile profile, EventStateMonitor<TView, TEvent> stateMonitor) : base(expression, profile, stateMonitor) { }

    public MutationStrategy<TView, TEvent> AndRowLocator(Func<TEvent, EventEnvelope?, KeyValuePair<string, Guid>> locatorExpression, ProjectionRowOperation? rowOperation = null)
    {
        StateMonitor.RowLocationMethod = RowLocationMethod.Explicit;
        Expression.UsingRowLocator(Profile, locatorExpression, rowOperation);
        return new MutationStrategy<TView, TEvent>(Expression, Profile, StateMonitor);
    }
}
