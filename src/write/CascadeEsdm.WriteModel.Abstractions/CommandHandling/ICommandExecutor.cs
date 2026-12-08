using CascadeEsdm.Contracts.Commands;
using CascadeEsdm.SharedKernel.Aggregates;
using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.SharedKernel.Security;
using System.ComponentModel;

namespace CascadeEsdm.WriteModel.CommandHandling;

#pragma warning disable CS0618 // Type or member is obsolete
public interface ICommandExecutor<in TCommand, TAggregate> : ICommandExecutor<TAggregate>
#pragma warning restore CS0618 // Type or member is obsolete
    where TCommand : ICommand
    where TAggregate : IAggregateRoot
{
    IAsyncEnumerable<EventEnvelope> ExecuteAsync(ICommandEnvelope<TCommand> envelope, TAggregate aggregate);
    Task<ISecurityDescriptor?> GetSecurityDescriptorAsync(ICommandEnvelope<TCommand> envelope, TAggregate aggregate);
}

[EditorBrowsable(EditorBrowsableState.Never)]
[Obsolete("Do not implement this interface directly. Implement ICommandExecutor<TCommand, TAggregate> instead.")]
public interface ICommandExecutor<TAggregate>
    where TAggregate : IAggregateRoot { }