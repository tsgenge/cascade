using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.Contracts.Commands;

namespace CascadeEsdm.WriteModel.Tests.FunctionalTests.Commands;

public record SharedPolicyTwoExecuted : ICommand
{
    public string PolicyName { get; init; } = nameof(SharedPolicyTwoExecuted);

    public Subject GetSubject(ICommandEnvelope envelope) => new(Guid.NewGuid(), "PolicyExecution");
}
