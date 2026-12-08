using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;

namespace CascadeEsdm.Contracts.Commands;

public interface ICommandEnvelope
{
    Guid Id { get; }
    AuthenticatedContext SecurityContext { get; }
    ClientChannel Channel { get; }
    DateTimeOffset Time { get; }
    string Type { get; }
    ICommand Command { get; }

    [Obsolete("Do not use this method in ESDM environments. This is for back compatibility only.")]
    EventEnvelope CreateEvent<TForAggregate>(IDomainEvent @event, int seqId = 0) where TForAggregate : class;
}

public interface ICommandEnvelope<out TCommand> : ICommandEnvelope
    where TCommand : ICommand
{
    new TCommand Command { get; }
}
