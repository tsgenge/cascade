using System.Diagnostics;
using System.Diagnostics.Metrics;
using CascadeEsdm.Logging.OpenTelemetry;
using CascadeEsdm.SharedKernel.Infrastructure.Logging;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CascadeEsdm.ReadModel.Tests.UnitTests.Logging;

public class OpenTelemetryLoggerTests
{
    [Fact]
    public void Constructor_WhenLoggerIsNull_ThrowsArgumentNullException()
    {
        var act = () => new OpenTelemetryLogger(null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void AddMetric_RecordsNamedHistogramMeasurement()
    {
        var logger = CreateLogger();
        var measurements = new List<double>();
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument.Meter.Name == "Provider.Telemetry" && instrument.Name == "coverage")
                meterListener.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<double>((_, measurement, _, _) => measurements.Add(measurement));
        listener.Start();

        logger.AddMetric("coverage", 95.5);

        measurements.Should().ContainSingle().Which.Should().Be(95.5);
    }

    [Fact]
    public void AddCustomEvent_WhenActivityIsCurrent_AddsEventTagsToThatActivity()
    {
        var logger = CreateLogger();
        using var listener = CreateActivityListener();
        using var operation = logger.StartOperation("operation");
        var activity = operation.Should().BeAssignableTo<Activity>().Subject;

        logger.AddCustomEvent("coverage-event", new Dictionary<string, string> { ["assembly"] = "infrastructure" });

        var activityEvent = activity.Events.Should().ContainSingle().Which;
        activityEvent.Name.Should().Be("coverage-event");
        activityEvent.Tags.Should().Contain(tag => tag.Key == "assembly" && (string?)tag.Value == "infrastructure");
    }

    [Fact]
    public void AddCustomEvent_LogsStructuredCustomEventScope()
    {
        var capture = new CapturingLogger<OpenTelemetryLogger>();
        var logger = new OpenTelemetryLogger(capture);

        logger.AddCustomEvent("coverage-event", new Dictionary<string, string> { ["assembly"] = "infrastructure" });

        capture.Entries.Should().ContainSingle().Which.Message.Should().Be("coverage-event");
        var scopeValues = capture.Scopes.Should().ContainSingle().Which
            .Should().BeAssignableTo<IEnumerable<KeyValuePair<string, object?>>>().Subject;
        scopeValues.Should().Contain(pair => pair.Key == "microsoft.custom_event.name" && (string?)pair.Value == "coverage-event");
        scopeValues.Should().Contain(pair => pair.Key == "assembly" && (string?)pair.Value == "infrastructure");
    }

    [Fact]
    public void TrackException_LogsTheExceptionAsAnError()
    {
        var capture = new CapturingLogger<OpenTelemetryLogger>();
        var logger = new OpenTelemetryLogger(capture);
        var exception = new InvalidOperationException("coverage");

        logger.TrackException(exception);

        var entry = capture.Entries.Should().ContainSingle().Which;
        entry.Level.Should().Be(LogLevel.Error);
        entry.Exception.Should().BeSameAs(exception);
    }

    [Theory]
    [InlineData(TelemetryOperationKind.Server, ActivityKind.Server)]
    [InlineData(TelemetryOperationKind.Client, ActivityKind.Client)]
    [InlineData(TelemetryOperationKind.Producer, ActivityKind.Producer)]
    [InlineData(TelemetryOperationKind.Consumer, ActivityKind.Consumer)]
    [InlineData(TelemetryOperationKind.Internal, ActivityKind.Internal)]
    public void StartOperation_WhenListening_StartsActivityWithMappedKind(TelemetryOperationKind operationKind, ActivityKind activityKind)
    {
        var logger = CreateLogger();
        using var listener = CreateActivityListener();

        using var operation = logger.StartOperation("mapped-operation", kind: operationKind);

        var activity = operation.Should().BeAssignableTo<Activity>().Subject;
        activity.DisplayName.Should().Be("mapped-operation");
        activity.Kind.Should().Be(activityKind);
    }

    [Fact]
    public void StartOperation_WhenNoListenerIsActive_ReturnsNoopDisposable()
    {
        var logger = CreateLogger();

        using var operation = logger.StartOperation("unobserved-operation");

        operation.Should().BeSameAs(NoopDisposable.Instance);
    }

    [Fact]
    public void StartOperation_WhenParentIsValid_UsesParentContext()
    {
        var logger = CreateLogger();
        using var listener = CreateActivityListener();
        var parent = new TelemetryParent(
            "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01",
            "state=value");

        using var operation = logger.StartOperation("child-operation", parent);

        var activity = operation.Should().BeAssignableTo<Activity>().Subject;
        activity.TraceId.ToString().Should().Be("4bf92f3577b34da6a3ce929d0e0e4736");
        activity.ParentSpanId.ToString().Should().Be("00f067aa0ba902b7");
    }

    [Fact]
    public void StartOperation_WhenParentCannotBeParsed_FallsBackToUnparentedActivity()
    {
        var logger = CreateLogger();
        using var listener = CreateActivityListener();
        var parent = new TelemetryParent("not-a-trace-parent", "state=value");

        using var operation = logger.StartOperation("fallback-operation", parent);

        var activity = operation.Should().BeAssignableTo<Activity>().Subject;
        activity.TraceId.ToString().Should().NotBe("4bf92f3577b34da6a3ce929d0e0e4736");
    }

    [Fact]
    public void UsingOpenTelemetry_ReplacesTelemetryLoggerWithScopedOpenTelemetryLogger()
    {
        var services = new ServiceCollection();

        services.AddCascadeEsdm(cascade => cascade.WithInfrastructure(infrastructure =>
            infrastructure.UsingOpenTelemetry()));

        services.Where(descriptor => descriptor.ServiceType == typeof(ITelemetryLogger)).Should().ContainSingle()
            .Which.Should().Match<ServiceDescriptor>(descriptor =>
                descriptor.ImplementationType == typeof(OpenTelemetryLogger) &&
                descriptor.Lifetime == ServiceLifetime.Scoped);
    }

    private static OpenTelemetryLogger CreateLogger()
    {
        return new OpenTelemetryLogger(new CapturingLogger<OpenTelemetryLogger>());
    }

    private static ActivityListener CreateActivityListener()
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Provider.Telemetry",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            SampleUsingParentId = (ref ActivityCreationOptions<string> _) => ActivitySamplingResult.AllDataAndRecorded
        };
        ActivitySource.AddActivityListener(listener);
        return listener;
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<(LogLevel Level, Exception? Exception, string Message)> Entries { get; } = [];
        public List<object?> Scopes { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            Scopes.Add(state);
            return NoopDisposable.Instance;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add((logLevel, exception, formatter(state, exception)));
        }
    }
}
