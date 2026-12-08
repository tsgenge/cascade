using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.SharedKernel.Aggregates;

namespace CascadeEsdm.Contracts.Commands;

public static class CommandEnvelopeExtensions
{
    public static EventEnvelope CreateEvent<TForAggregate>(this ICommandEnvelope envelope, IDomainEvent @event,
        TForAggregate aggregate)
        where TForAggregate : class
    {
        var seqId = 0;
        if (aggregate is IAggregateRoot realAggregate) {
            realAggregate.LastSequence += 1;
            seqId = realAggregate.LastSequence;
        }

        return new EventEnvelope(
            EventSource.ForAggregate<TForAggregate>(envelope.Id, envelope.Type),
            envelope.Command.GetSubject(envelope),
            envelope.SecurityContext,
            envelope.Channel,
            @event,
            seqId);
    }
}
