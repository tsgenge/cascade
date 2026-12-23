using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SharedKernel.Infrastructure.Logging;
using CascadeEsdm.SharedKernel.Security;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace CascadeEsdm.SharedKernel.UnitTests.Infrastructure;

public class SharedInfrastructureTests
{
    [Fact]
    public void TelemetryParent_IsValidOnlyWhenBothValuesArePresent()
    {
        new TelemetryParent("trace", "state").IsValid.Should().BeTrue();
        new TelemetryParent("", "state").IsValid.Should().BeFalse();
        new TelemetryParent("trace", "").IsValid.Should().BeFalse();
    }

    [Fact]
    public void NoopTelemetryLogger_AddMetric_DoesNotThrow()
    {
        var logger = new NoopTelemetryLogger(NullLogger<NoopTelemetryLogger>.Instance);

        var act = () => logger.AddMetric("coverage", 95);

        act.Should().NotThrow();
    }

    [Fact]
    public void NoopTelemetryLogger_StartOperation_ReturnsDisposable()
    {
        var logger = new NoopTelemetryLogger(NullLogger<NoopTelemetryLogger>.Instance);

        using var operation = logger.StartOperation("test", new TelemetryParent("trace", "state"), TelemetryOperationKind.Server);

        operation.Should().NotBeNull();
    }


    [Fact]
    public void NoopTelemetryLogger_AddCustomEvent_DoesNotThrow()
    {
        var logger = new NoopTelemetryLogger(NullLogger<NoopTelemetryLogger>.Instance);

        var act = () => logger.AddCustomEvent("coverage", new Dictionary<string, string> { ["assembly"] = "shared" });

        act.Should().NotThrow();
    }

    [Fact]
    public void NoopDisposable_Dispose_DoesNotThrow()
    {
        var act = () => NoopDisposable.Instance.Dispose();

        act.Should().NotThrow();
    }

    [Fact]
    public void RoleBasedSecurityDescriptor_ExposesMutableSecurityDescriptors()
    {
        var descriptors = new Dictionary<string, Permissions> { ["orders"] = Permissions.Read };
        var descriptor = new RoleBasedSecurityDescriptor { SecurityDescriptors = descriptors };

        descriptor.SecurityDescriptors.Should().BeSameAs(descriptors);
    }

    [Fact]
    public void SerialisationBuilder_UseNewtonSoftSerialisation_CompletesWithoutChangingServices()
    {
        var services = new ServiceCollection();
        var builder = new SerialisationBuilder(services);

        builder.UseNewtonSoftSerialisation();

        services.Should().BeEmpty();
    }
}
