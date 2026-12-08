using CascadeEsdm.Contracts.Commands;
using Azure.Messaging.ServiceBus;
using CascadeEsdm.Messaging.AzureServiceBus;
using CascadeEsdm.OtherTestDomain.Schema.Domain.Monsters.Events;
using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Serialisation;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.TestDomain.People.Commands;
using CascadeEsdm.TestDomain.People.Events;
using CascadeEsdm.TestDomain.People.ValueObjects;
using CascadeEsdm.Testing;
using CascadeEsdm.WriteModel.CommandHandling;
using CascadeEsdm.WriteModel.Tests.FunctionalTests.Environment;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using Xunit.Abstractions;

namespace CascadeEsdm.WriteModel.Tests.FunctionalTests;

public class PolicyListeningTests : TestBase
{
    public PolicyListeningTests(ITestOutputHelper output, WriteContext environment,
        SharedContainerFixture containers) : base(output, environment, containers) { }

    [Fact]
    public async Task Policy_Listens_And_Invokes_Command()
    {
        var channel = Environment.ServiceProvider.GetRequiredService<MessageChannel<RemovePerson>>();
        await channel.Clear();

        var addHandler = Environment.ServiceProvider.GetRequiredService<ICommandHandler<AddPerson>>();
        var result = await addHandler.HandleAsync(new CommandEnvelope<AddPerson>(
            new AddPerson(new FirstName("Tim"), new LastName("Here"), new MobileNumber("07000000000")),
            AuthenticatedContext.Empty,
            ClientChannel.Empty));
        var addEvent = result.Events.First(e => e.Type == nameof(PersonAdded));

        var envelope = new EventEnvelope(
            new EventSource("MonsterAggregate", Guid.NewGuid(), "EatPerson"),
            new Subject(Guid.NewGuid(), "Monster"),
            AuthenticatedContext.Empty,
            ClientChannel.Empty,
            new PersonEaten(addEvent.Subject.Id, 500), 0);

        var payload = JsonSerializer.Serialize(envelope, DefaultSerialisationSettings.ForMessageBus());

        var client =
            Environment.ServiceProvider.GetRequiredKeyedService<ServiceBusClient>(nameof(ServiceBusReceiverBuilder));
        var sender = client.CreateSender("example-stream");
        await sender.SendMessageAsync(new ServiceBusMessage(payload) { SessionId = envelope.Subject.Value });

        var policyResult = await channel.WaitForNextAsync(TimeSpan.FromSeconds(5));
        policyResult.Should().NotBeNull();
        policyResult.Should().Be(new RemovePerson(new PersonId(addEvent.Subject.Id)));
    }
}