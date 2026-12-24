using System.Collections.Concurrent;
using System.Diagnostics;
using Azure.Core.Pipeline;
using Azure.Monitor.OpenTelemetry.Exporter;
using CascadeEsdm.Logging.ApplicationInsights;
using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SharedKernel.Infrastructure.Logging;
using FluentAssertions;
using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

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

        harness.Logger.AddMetric("coverage", 95.5);
        harness.CollectMetrics();

        harness.Metrics.Should().ContainSingle(metric =>
            metric.Name == "coverage" &&
            metric.Type == MetricType.Histogram &&
            metric.Sum == 95.5 &&
            metric.Count == 1 &&
            metric.Min == 95.5 &&
            metric.Max == 95.5);
    }

    [Fact]
    public void AddCustomEvent_TracksEventTelemetryWithProperties()
    {
        using var harness = new TelemetryHarness();

        harness.Logger.AddCustomEvent("coverage-event", new Dictionary<string, string> { ["assembly"] = "infrastructure" });

        var log = harness.Logs.Should().ContainSingle().Which;
        log.LogLevel.Should().Be(Microsoft.Extensions.Logging.LogLevel.Information);
        log.Attributes["microsoft.custom_event.name"].Should().Be("coverage-event");
        log.Attributes["assembly"].Should().Be("infrastructure");
    }

    [Fact]
    public void TrackException_TracksExceptionTelemetry()
    {
        using var harness = new TelemetryHarness();
        var exception = new InvalidOperationException("coverage");

        harness.Logger.TrackException(exception);

        var log = harness.Logs.Should().ContainSingle().Which;
        log.LogLevel.Should().Be(Microsoft.Extensions.Logging.LogLevel.Error);
        log.Exception.Should().BeSameAs(exception);
        log.FormattedMessage.Should().Be("coverage");
    }

    [Fact]
    public void StartOperation_WhenInternalKind_SendsDependencyTelemetryOnDispose()
    {
        using var harness = new TelemetryHarness();

        var operation = harness.Logger.StartOperation("internal-operation");

        harness.Activities.Should().BeEmpty();
        operation.Dispose();
        var activity = harness.Activities.Should().ContainSingle().Which;
        activity.DisplayName.Should().Be("internal-operation");
        activity.Kind.Should().Be(ActivityKind.Client);
    }

    [Fact]
    public void StartOperation_WhenServerKind_SendsRequestTelemetryOnDispose()
    {
        using var harness = new TelemetryHarness();

        var operation = harness.Logger.StartOperation("server-operation", kind: TelemetryOperationKind.Server);

        harness.Activities.Should().BeEmpty();
        operation.Dispose();
        var activity = harness.Activities.Should().ContainSingle().Which;
        activity.DisplayName.Should().Be("server-operation");
        activity.Kind.Should().Be(ActivityKind.Server);
    }

    [Fact]
    public void StartOperation_WhenParentIsValid_SendsOperationWithParentContextOnDispose()
    {
        using var harness = new TelemetryHarness();
        var parent = new TelemetryParent(
            "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01",
            "state=value");

        var operation = harness.Logger.StartOperation("child-operation", parent, TelemetryOperationKind.Consumer);

        harness.Activities.Should().BeEmpty();
        operation.Dispose();
        var activity = harness.Activities.Should().ContainSingle().Which;
        activity.DisplayName.Should().Be("child-operation");
        activity.TraceId.Should().Be("4bf92f3577b34da6a3ce929d0e0e4736");
        activity.ParentId.Should().StartWith("00-4bf92f3577b34da6a3ce929d0e0e4736-");
        activity.TraceState.Should().Be("state=value");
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
        private readonly BaseExportingMetricReader _metricReader;
        private readonly HttpClient _httpClient;
        private readonly ConcurrentQueue<CapturedActivity> _activities = new();
        private readonly ConcurrentQueue<CapturedLog> _logs = new();
        private readonly ConcurrentQueue<CapturedMetric> _metrics = new();

        public TelemetryHarness()
        {
            _httpClient = new HttpClient(new ImmediateSuccessHandler());
            _configuration = new TelemetryConfiguration
            {
                ConnectionString = "InstrumentationKey=00000000-0000-0000-0000-000000000000;IngestionEndpoint=https://localhost/",
                DisableTelemetry = false,
                DisableOfflineStorage = true,
                EnableLiveMetrics = false,
                EnableTraceBasedLogsSampler = false,
                SamplingRatio = 1.0f
            };
            _metricReader = new BaseExportingMetricReader(new CapturingMetricExporter(_metrics));
            _configuration.ConfigureOpenTelemetryBuilder(builder =>
            {
                builder.WithTracing(tracing => tracing.AddProcessor(
                    new SimpleActivityExportProcessor(new CapturingActivityExporter(_activities))));
                builder.WithLogging(
                    logging => logging.AddProcessor(new SimpleLogRecordExportProcessor(new CapturingLogExporter(_logs))),
                    options =>
                    {
                        options.IncludeFormattedMessage = true;
                        options.ParseStateValues = true;
                    });
                builder.WithMetrics(metrics => metrics.AddReader(_metricReader));
                builder.Services.Configure<AzureMonitorExporterOptions>(options =>
                {
                    options.EnableStandardMetrics = false;
                    options.EnablePerformanceCounters = false;
                    options.EnableLiveMetrics = false;
                    options.DisableOfflineStorage = true;
                    options.Transport = new HttpClientTransport(_httpClient);
                });
            });
            Logger = new ApplicationInsightsLogger(new TelemetryClient(_configuration));
        }

        public ApplicationInsightsLogger Logger { get; }

        public IReadOnlyCollection<CapturedActivity> Activities => _activities.ToArray();

        public IReadOnlyCollection<CapturedLog> Logs => _logs.ToArray();

        public IReadOnlyCollection<CapturedMetric> Metrics => _metrics.ToArray();

        public void CollectMetrics()
        {
            _metricReader.Collect();
        }

        public void Dispose()
        {
            _configuration.Dispose();
            _httpClient.Dispose();
        }
    }

    private sealed class ImmediateSuccessHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent("{}")
            });
        }
    }

    private sealed record CapturedActivity(string DisplayName, ActivityKind Kind, string TraceId, string? ParentId, string? TraceState);

    private sealed record CapturedLog(
        string? FormattedMessage,
        Dictionary<string, object?> Attributes,
        Exception? Exception,
        Microsoft.Extensions.Logging.LogLevel LogLevel);

    private sealed record CapturedMetric(string Name, MetricType Type, double Sum, long Count, double Min, double Max);

    private sealed class CapturingActivityExporter : BaseExporter<Activity>
    {
        private readonly ConcurrentQueue<CapturedActivity> _activities;

        public CapturingActivityExporter(ConcurrentQueue<CapturedActivity> activities)
        {
            _activities = activities;
        }

        public override ExportResult Export(in Batch<Activity> batch)
        {
            foreach (var activity in batch)
            {
                _activities.Enqueue(new CapturedActivity(
                    activity.DisplayName,
                    activity.Kind,
                    activity.TraceId.ToString(),
                    activity.ParentId,
                    activity.TraceStateString));
            }

            return ExportResult.Success;
        }
    }

    private sealed class CapturingLogExporter : BaseExporter<LogRecord>
    {
        private readonly ConcurrentQueue<CapturedLog> _logs;

        public CapturingLogExporter(ConcurrentQueue<CapturedLog> logs)
        {
            _logs = logs;
        }

        public override ExportResult Export(in Batch<LogRecord> batch)
        {
            foreach (var log in batch)
            {
                _logs.Enqueue(new CapturedLog(
                    log.FormattedMessage,
                    log.Attributes?.ToDictionary(pair => pair.Key, pair => pair.Value) ?? [],
                    log.Exception,
                    log.LogLevel));
            }

            return ExportResult.Success;
        }
    }

    private sealed class CapturingMetricExporter : BaseExporter<OpenTelemetry.Metrics.Metric>
    {
        private readonly ConcurrentQueue<CapturedMetric> _metrics;

        public CapturingMetricExporter(ConcurrentQueue<CapturedMetric> metrics)
        {
            _metrics = metrics;
        }

        public override ExportResult Export(in Batch<OpenTelemetry.Metrics.Metric> batch)
        {
            foreach (var metric in batch)
            {
                foreach (var point in metric.GetMetricPoints())
                {
                    point.TryGetHistogramMinMaxValues(out var min, out var max);
                    _metrics.Enqueue(new CapturedMetric(
                        metric.Name,
                        metric.MetricType,
                        point.GetHistogramSum(),
                        point.GetHistogramCount(),
                        min,
                        max));
                }
            }

            return ExportResult.Success;
        }
    }
}
