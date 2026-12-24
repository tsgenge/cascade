using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SignalR;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Azure.SignalR.Management;
using NSubstitute;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Composition;

public class SignalRViewNotifierTests
{
    [Fact]
    public async Task ViewChangedAsync_GroupsProjectionsByEffectAndSendsViewPayloadToGroups()
    {
        var context = Substitute.For<ServiceHubContext>();
        var clients = Substitute.For<IHubClients>();
        var clientProxy = Substitute.For<IClientProxy>();
        context.Clients.Returns(clients);
        clients.Groups(Arg.Any<IReadOnlyList<string>>()).Returns(clientProxy);
        var notifier = new SignalRViewNotifier(context);
        var scope = new ViewScope("scope");
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var parentId = Guid.NewGuid();
        var removedId = Guid.NewGuid();
        var projections = new[]
        {
            new Projection<CoverageSignalRView>(ProjectionEffect.Added,
                new CoverageSignalRView { Id = firstId, ParentId = parentId }, scope),
            new Projection<CoverageSignalRView>(ProjectionEffect.Added,
                new CoverageSignalRView { Id = secondId }, scope),
            new Projection<CoverageSignalRView>(ProjectionEffect.Removed,
                new CoverageSignalRView { Id = removedId }, scope)
        };
        var envelope = CreateEnvelope();

        await notifier.ViewChangedAsync(projections, envelope);

        var notificationGroup = scope.AsNotificationGroup().Value;
        clients.Received(1).Groups(Arg.Is<IReadOnlyList<string>>(groups =>
            groups.SequenceEqual(new[] { firstId.ToString("n"), notificationGroup, secondId.ToString("n") })));
        clients.Received(1).Groups(Arg.Is<IReadOnlyList<string>>(groups =>
            groups.SequenceEqual(new[] { removedId.ToString("n"), notificationGroup })));
        await clientProxy.Received(1).SendCoreAsync("viewAdded",
            Arg.Is<object?[]>(args => args.Length == 1 &&
                                      AddedPayloadMatches(args[0]!, firstId, secondId, parentId,
                                          notificationGroup, envelope.Type)),
            Arg.Any<CancellationToken>());
        await clientProxy.Received(1).SendCoreAsync("viewRemoved",
            Arg.Is<object?[]>(args => args.Length == 1 &&
                                      RemovedPayloadMatches(args[0]!, removedId, notificationGroup, envelope.Type)),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void Constructor_WhenContextNull_ThrowsArgumentNullException()
    {
        var act = () => new SignalRViewNotifier(null!);

        act.Should().Throw<ArgumentNullException>()
            .Which.ParamName.Should().Be("context");
    }

    private static bool AddedPayloadMatches(object payload, Guid firstId, Guid secondId, Guid parentId,
        string notificationGroup, string eventType)
    {
        var ids = GetPayloadProperty<IEnumerable<Guid>>(payload, "ids").ToList();
        var parents = GetPayloadProperty<IEnumerable<Guid?>>(payload, "parents").ToList();
        var groups = GetPayloadProperty<IReadOnlyList<string>>(payload, "groups");

        return ids.SequenceEqual(new[] { firstId, secondId }) &&
               parents.SequenceEqual(new Guid?[] { parentId }) &&
               GetPayloadProperty<string>(payload, "view") == "coveragesignalr" &&
               GetPayloadProperty<string>(payload, "eventType") == eventType &&
               groups.SequenceEqual(new[] { firstId.ToString("n"), notificationGroup, secondId.ToString("n") });
    }

    private static bool RemovedPayloadMatches(object payload, Guid removedId, string notificationGroup,
        string eventType)
    {
        var ids = GetPayloadProperty<IEnumerable<Guid>>(payload, "ids").ToList();
        var parents = GetPayloadProperty<IEnumerable<Guid?>>(payload, "parents").ToList();
        var groups = GetPayloadProperty<IReadOnlyList<string>>(payload, "groups");

        return ids.SequenceEqual(new[] { removedId }) &&
               parents.Count == 0 &&
               GetPayloadProperty<string>(payload, "view") == "coveragesignalr" &&
               GetPayloadProperty<string>(payload, "eventType") == eventType &&
               groups.SequenceEqual(new[] { removedId.ToString("n"), notificationGroup });
    }

    private static T GetPayloadProperty<T>(object payload, string property)
    {
        return (T)payload.GetType().GetProperty(property)!.GetValue(payload)!;
    }

    private static EventEnvelope CreateEnvelope()
    {
        return new EventEnvelope(
            new EventSource("TestAssembly/TestAggregate", Guid.NewGuid(), "TestCommand"),
            new Subject(Guid.NewGuid(), "TestAggregate"),
            new AuthenticatedContext(new UserIdentity(Guid.NewGuid()), new Tenant(Guid.NewGuid())),
            ClientChannel.Empty,
            new CoverageDomainEvent(),
            1);
    }

    private sealed class CoverageDomainEvent : IDomainEvent;

    private sealed class CoverageSignalRView : IView
    {
        public Guid Id { get; set; }
        public DateTimeOffset Created { get; set; }
        public DateTimeOffset Modified { get; set; }
        public IList<string> ClientPermissions { get; set; } = [];
        public Guid? ParentId { get; set; }
    }
}
