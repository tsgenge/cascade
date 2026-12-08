using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.Contracts.Commands;

namespace CascadeEsdm.WriteModel.Tests.FunctionalTests.Commands;

public record PartitionedPolicyOneExecuted : ICommand
{
    public string PolicyName { get; init; } = nameof(PartitionedPolicyOneExecuted);

    public Subject GetSubject(ICommandEnvelope envelope) => new(Guid.NewGuid(), "PolicyExecution");
}
