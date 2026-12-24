using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Projecting.Configuration;
using CascadeEsdm.ReadModel.Projecting.Decorators;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SharedKernel.Infrastructure.Concurrency;
using CascadeEsdm.SharedKernel.Infrastructure.Logging;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Projecting;

public class ProjectorDecoratorCoverageTests
{
    [Fact]
    public async Task ProjectorTelemetryDecorator_WhenInnerProjectorFails_TracksExceptionAndRethrows()
    {
        var envelope = CreateEnvelope();
        var expected = new InvalidOperationException("projection failed");
        var inner = Substitute.For<IViewProjector<DecoratorView>>();
        inner.ProjectAsync(envelope).ThrowsAsync(expected);
        var telemetryLogger = Substitute.For<ITelemetryLogger>();
        telemetryLogger.StartOperation(Arg.Any<string>()).Returns(NoopDisposable.Instance);
        var sut = new ProjectorTelemetryDecorator<DecoratorView>(telemetryLogger,
            NullLogger<ProjectorTelemetryDecorator<DecoratorView>>.Instance, inner);

        var act = () => sut.ProjectAsync(envelope);

        var failure = await act.Should().ThrowAsync<InvalidOperationException>();
        failure.Which.Should().BeSameAs(expected);
        telemetryLogger.Received(1).TrackException(expected);
    }

    [Fact]
    public async Task ProjectorConcurrencyDecorator_WhenViewIsMultiAggregate_AcquiresSubjectScopedLock()
    {
        var envelope = CreateEnvelope();
        var capabilityEvaluator = Substitute.For<IViewCapabilityEvaluator<DecoratorView>>();
        capabilityEvaluator.IsMultiAggregateView().Returns(true);
        var projectionResult = new ProjectionResult<DecoratorView>(ProjectionOutcome.Success);
        var inner = Substitute.For<IViewProjector<DecoratorView>>();
        inner.ProjectAsync(envelope).Returns(projectionResult);
        var distributedLock = Substitute.For<IDistributedLock>();
        var lockProvider = Substitute.For<IDistributedLockProvider>();
        lockProvider.AcquireLockAsync(Arg.Any<string>()).Returns(distributedLock);
        var sut = new ProjectorConcurrencyDecorator<DecoratorView>(capabilityEvaluator, inner, lockProvider,
            NullLogger<ProjectorConcurrencyDecorator<DecoratorView>>.Instance);

        var result = await sut.ProjectAsync(envelope);

        result.Should().BeSameAs(projectionResult);
        await lockProvider.Received(1).AcquireLockAsync($"decoratorview/{envelope.Subject.Value}");
        await inner.Received(1).ProjectAsync(envelope);
    }

    private static EventEnvelope CreateEnvelope()
    {
        return new EventEnvelope(
            new EventSource("DecoratorAggregate", Guid.NewGuid(), "DecoratorCommand"),
            new Subject(Guid.NewGuid(), "DecoratorAggregate"),
            new AuthenticatedContext(new UserIdentity(Guid.NewGuid()), new Tenant(Guid.NewGuid())),
            ClientChannel.Empty,
            new DecoratorEvent(),
            1);
    }

    private sealed record DecoratorEvent : IDomainEvent;

    public sealed class DecoratorView : IView
    {
        public Guid Id { get; set; }
        public DateTimeOffset Created { get; set; }
        public DateTimeOffset Modified { get; set; }
        public IList<string> ClientPermissions { get; set; } = [];
        public Guid? ParentId { get; set; }
    }
}
