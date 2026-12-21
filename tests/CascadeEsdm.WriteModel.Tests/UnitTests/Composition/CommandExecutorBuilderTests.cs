using CascadeEsdm.Contracts.Commands;
using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.SharedKernel.Aggregates;
using CascadeEsdm.SharedKernel.Security;
using CascadeEsdm.WriteModel.CommandHandling;
using CascadeEsdm.WriteModel.Composition;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.Composition;

public class CommandExecutorBuilderTests
{
    [Fact]
    public void AddCommandExecutor_RegistersExecutorAndAggregateLevelCompatibilityInterface()
    {
        var services = new ServiceCollection();
        var builder = new CommandExecutorBuilder(services);

        builder.AddCommandExecutor<TestExecutor>();

        using var provider = services.BuildServiceProvider();
        var executor = provider.GetRequiredService<ICommandExecutor<TestCommand, TestAggregate>>();
        var compatibilityInterface = typeof(ICommandExecutor<TestCommand, TestAggregate>).GetInterfaces().Single();
        provider.GetRequiredService(compatibilityInterface).Should().BeSameAs(executor);
    }

    private class TestExecutor : ICommandExecutor<TestCommand, TestAggregate>
    {
        public async IAsyncEnumerable<EventEnvelope> ExecuteAsync(ICommandEnvelope<TestCommand> envelope, TestAggregate aggregate)
        {
            await Task.CompletedTask;
            yield break;
        }

        public Task<ISecurityDescriptor?> GetSecurityDescriptorAsync(ICommandEnvelope<TestCommand> envelope, TestAggregate aggregate)
        {
            return Task.FromResult<ISecurityDescriptor?>(null);
        }
    }

    private class TestAggregate : IAggregateRoot
    {
        public Guid Id { get; set; }
        public int LastSequence { get; set; }
    }

    private record TestCommand(Guid Id) : ICommand
    {
        public Subject GetSubject(ICommandEnvelope envelope)
        {
            return Subject.ForAggregate<TestAggregate>(Id);
        }
    }
}
