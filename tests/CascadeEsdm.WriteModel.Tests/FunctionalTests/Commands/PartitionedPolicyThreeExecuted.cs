using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.Contracts.Commands;

namespace CascadeEsdm.WriteModel.Tests.FunctionalTests.Commands;

public record PartitionedPolicyThreeExecuted : ICommand
{
    public string PolicyName { get; init; } = nameof(PartitionedPolicyThreeExecuted);

    public Subject GetSubject(ICommandEnvelope envelope) => new(Guid.NewGuid(), "PolicyExecution");
}
