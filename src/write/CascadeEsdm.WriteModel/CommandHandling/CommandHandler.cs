using CascadeEsdm.Contracts.Commands;
using CascadeEsdm.SharedKernel.Aggregates;
using CascadeEsdm.Contracts.Events;
using CascadeEsdm.SharedKernel.Exceptions;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.WriteModel.Exceptions;
using CascadeEsdm.WriteModel.Hydration;
using CascadeEsdm.WriteModel.Security;

namespace CascadeEsdm.WriteModel.CommandHandling;

internal abstract class CommandHandler<TCommand, TAggregate, TResponse> : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand
    where TAggregate : IAggregateRoot
    where TResponse : ICommandResponse
{
    private readonly ICommandAuthoriser _authoriser;
    private readonly ICommandExecutorFactory<TAggregate> _executorFactory;
    private readonly IAggregateHydrator<TAggregate> _hydrator;

    protected CommandHandler(IAggregateHydrator<TAggregate> hydrator, ICommandAuthoriser authoriser,
        ICommandExecutorFactory<TAggregate> executorFactory)
    {
        _hydrator = hydrator ?? throw new ArgumentNullException(nameof(hydrator));
        _authoriser = authoriser ?? throw new ArgumentNullException(nameof(authoriser));
        _executorFactory = executorFactory ?? throw new ArgumentNullException(nameof(executorFactory));
    }

    public async Task<TResponse> HandleAsync(ICommandEnvelope<TCommand> commandEnvelope)
    {
        var aggregate = await _hydrator.HydrateAsync(GetSubjectId(commandEnvelope), commandEnvelope.SecurityContext);

        var events = await ExecuteCommandAsync(commandEnvelope, aggregate);

        return CreateResponse(commandEnvelope, aggregate, events);
    }

    protected virtual async Task<IReadOnlyList<EventEnvelope>> ExecuteCommandAsync(ICommandEnvelope<TCommand> envelope,
        TAggregate aggregate)
    {
        var executor = _executorFactory.GetFor<TCommand>();

        await _authoriser.CanAsync(envelope,
            await executor.GetSecurityDescriptorAsync(envelope, aggregate));

        var events = new List<EventEnvelope>();
        try {
            var eventFeed = executor.ExecuteAsync(envelope, aggregate);

            var invalidEvents = new List<EventEnvelope>();
            await foreach (var evt in eventFeed) {
                events.Add(evt);
                if (!VerifyEventMetaData(envelope, evt))
                    invalidEvents.Add(evt);
            }

            if (invalidEvents.Any()) {
                throw new InvalidCommandExecutorImplementation(typeof(TCommand).Name);
            }
        }
        catch (ExceptionBase) {
            throw;
        }
        catch (Exception ex) {
            throw new CommandProcessingException(ex);
        }

        return events;
    }

    private static bool VerifyEventMetaData(ICommandEnvelope<TCommand> envelope, EventEnvelope evt)
    {
        return evt.Subject == envelope.Command.GetSubject(envelope)
               && evt.Source == EventSource.ForAggregate<TAggregate>(envelope.Id, envelope.Type)
               && evt.SecurityContext == envelope.SecurityContext
               && evt.Channel == envelope.Channel;
    }

    protected virtual Guid GetSubjectId(ICommandEnvelope<TCommand> commandEnvelope)
    {
        return commandEnvelope.Command.GetSubject(commandEnvelope).Id;
    }

    protected abstract TResponse CreateResponse(ICommandEnvelope<TCommand> commandEnvelope, TAggregate aggregate,
        IReadOnlyList<EventEnvelope> events);
}

internal class CommandHandler<TCommand, TAggregate> : CommandHandler<TCommand, TAggregate, ICommandResponse>,
    ICommandHandler<TCommand>
    where TCommand : ICommand
    where TAggregate : IAggregateRoot
{
    public CommandHandler(IAggregateHydrator<TAggregate> hydrator, ICommandAuthoriser authoriser,
        ICommandExecutorFactory<TAggregate> executorFactory) : base(hydrator, authoriser, executorFactory) { }

    protected override ICommandResponse CreateResponse(ICommandEnvelope<TCommand> commandEnvelope, TAggregate aggregate,
        IReadOnlyList<EventEnvelope> events)
    {
        return new CommandResponse(commandEnvelope, commandEnvelope.Command.GetSubject(commandEnvelope), events);
    }
}