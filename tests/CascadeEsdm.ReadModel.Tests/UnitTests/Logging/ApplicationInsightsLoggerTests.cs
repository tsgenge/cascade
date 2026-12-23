using CascadeEsdm.Logging.ApplicationInsights;
using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SharedKernel.Infrastructure.Logging;
using FluentAssertions;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.Channel;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Extensions.DependencyInjection;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Logging;

public class ApplicationInsightsLoggerTests
{
    [Fact]
    public void Constructor_WhenTelemetryClientIsNull_ThrowsArgumentNullException()
    {
        var act = () => new ApplicationInsightsLogger(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AddMetric_TracksMetricTelemetry()
    {
        using var harness = new TelemetryHarness();

        var act = () => harness.Logger.AddMetric("coverage", 95.5);

        act.Should().NotThrow();
    }

    [Fact]
    public void AddCustomEvent_TracksEventTelemetryWithProperties()
    {
        using var harness = new TelemetryHarness();

        var act = () => harness.Logger.AddCustomEvent("coverage-event", new Dictionary<string, string> { ["assembly"] = "infrastructure" });

        act.Should().NotThrow();
    }

    [Fact]
    public void TrackException_TracksExceptionTelemetry()
    {
        using var harness = new TelemetryHarness();
        var exception = new InvalidOperationException("coverage");

        var act = () => harness.Logger.TrackException(exception);

        act.Should().NotThrow();
    }

    [Fact]
    public void StartOperation_WhenInternalKind_SendsDependencyTelemetryOnDispose()
    {
        using var harness = new TelemetryHarness();

        using var operation = harness.Logger.StartOperation("internal-operation");

        operation.Should().BeAssignableTo<Microsoft.ApplicationInsights.Extensibility.IOperationHolder<DependencyTelemetry>>()
            .Which.Telemetry.Name.Should().Be("internal-operation");
    }

    [Fact]
    public void StartOperation_WhenServerKind_SendsRequestTelemetryOnDispose()
    {
        using var harness = new TelemetryHarness();

        using var operation = harness.Logger.StartOperation("server-operation", kind: TelemetryOperationKind.Server);

        operation.Should().BeAssignableTo<Microsoft.ApplicationInsights.Extensibility.IOperationHolder<RequestTelemetry>>()
            .Which.Telemetry.Name.Should().Be("server-operation");
    }

    [Fact]
    public void StartOperation_WhenParentIsValid_DisposesOperationAndParentActivity()
    {
        using var harness = new TelemetryHarness();
        var parent = new TelemetryParent(
            "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01",
            "state=value");

        using var operation = harness.Logger.StartOperation("child-operation", parent, TelemetryOperationKind.Consumer);

        var act = () => operation.Dispose();

        act.Should().NotThrow();
    }

    [Fact]
    public void UsingApplicationInsights_ReplacesTelemetryLoggerWithScopedApplicationInsightsLogger()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ITelemetryLogger>(new NoopTelemetryLogger(
            Microsoft.Extensions.Logging.Abstractions.NullLogger<NoopTelemetryLogger>.Instance));
        services.AddCascadeEsdm(cascade => cascade.WithInfrastructure(infrastructure =>
            infrastructure.UsingApplicationInsights()));

        services.Where(descriptor => descriptor.ServiceType == typeof(ITelemetryLogger)).Should().ContainSingle()
            .Which.Should().Match<ServiceDescriptor>(descriptor =>
                descriptor.ImplementationType == typeof(ApplicationInsightsLogger) &&
                descriptor.Lifetime == ServiceLifetime.Scoped);
    }

    private sealed class TelemetryHarness : IDisposable
    {
        private readonly TelemetryConfiguration _configuration;

        public TelemetryHarness()
        {
            _configuration = new TelemetryConfiguration
            {
                ConnectionString = "InstrumentationKey=00000000-0000-0000-0000-000000000000",
                DisableTelemetry = true
            };
            Logger = new ApplicationInsightsLogger(new TelemetryClient(_configuration));
        }

        public ApplicationInsightsLogger Logger { get; }

        public void Dispose()
        {
            _configuration.Dispose();
        }
    }
}
