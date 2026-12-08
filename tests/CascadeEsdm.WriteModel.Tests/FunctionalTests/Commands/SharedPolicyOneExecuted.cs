using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.Contracts.Commands;

namespace CascadeEsdm.WriteModel.Tests.FunctionalTests.Commands;

public record SharedPolicyOneExecuted : ICommand
{
    public string PolicyName { get; init; } = nameof(SharedPolicyOneExecuted);

    public Subject GetSubject(ICommandEnvelope envelope) => new(Guid.NewGuid(), "PolicyExecution");
}
