using Azure.Storage.Blobs;
using CascadeEsdm.SharedKernel.Composition;
using FluentAssertions;
using Medallion.Threading;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.DistributedLocks;

public class DistributedLockTests
{
    [Fact]
    public void Dispose_ReleasesUnderlyingSynchronizationHandle()
    {
        var handle = Substitute.For<IDistributedSynchronizationHandle>();
        var type = typeof(CascadeEsdm.DistributedLocks.DistributedLockBuilder).Assembly
            .GetType("CascadeEsdm.DistributedLocks.DistributedLock")!;
        var distributedLock = (IDisposable)Activator.CreateInstance(type, handle)!;

        distributedLock.Dispose();

        handle.Received(1).Dispose();
    }

    [Fact]
    public void UsingAzureDistributedLocks_WithoutConnectionString_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        var infrastructureBuilder = new InfrastructureBuilder(services);

        var act = () => infrastructureBuilder.UsingAzureDistributedLocks(_ => { });

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("Connection string is required for distributed locks.");
    }

    [Fact]
    public void UsingAzureDistributedLocks_WithConnectionStringAndContainer_RegistersDistributedLockServices()
    {
        var services = new ServiceCollection();
        var infrastructureBuilder = new InfrastructureBuilder(services);

        var result = infrastructureBuilder.UsingAzureDistributedLocks(builder =>
        {
            builder.WithConnectionString("UseDevelopmentStorage=true");
            builder.WithBlobContainer("custom-locks");
        });

        result.Should().BeSameAs(infrastructureBuilder);
        services.Should().Contain(s => s.ServiceType == typeof(BlobContainerClient));
        services.Should().Contain(s => s.ServiceType == typeof(Medallion.Threading.IDistributedLockProvider));
        services.Should().Contain(s => s.ServiceType == typeof(CascadeEsdm.SharedKernel.Infrastructure.Concurrency.IDistributedLockProvider));
    }
}
