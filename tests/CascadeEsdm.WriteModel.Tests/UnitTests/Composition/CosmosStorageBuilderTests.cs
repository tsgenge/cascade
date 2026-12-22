using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using CascadeEsdm.Storage.CosmosDb;
using FluentAssertions;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace CascadeEsdm.WriteModel.Tests.UnitTests.Composition;

public class CosmosStorageBuilderTests
{
    [Fact]
    public void Constructor_WhenInfrastructureBuilderNull_ThrowsArgumentNullException()
    {
        var constructor = typeof(CosmosStorageBuilder).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            types: new[] { typeof(InfrastructureBuilder) },
            modifiers: null)!;

        var act = () => constructor.Invoke(new object?[] { null });

        var exception = act.Should().Throw<TargetInvocationException>().Which;
        exception.InnerException.Should().BeOfType<ArgumentNullException>()
            .Which.ParamName.Should().Be("infraBuilder");
    }

    [Fact]
    public void UsingCosmosDbStorage_WhenViewContainerConfigured_RegistersDiscoverableMarkerImplementationType()
    {
        var services = new ServiceCollection();

        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingCosmosDbStorage(storage => storage
                    .WithConnectionString("test-connection-string")
                    .WithEventStreamContainer<TestEventStreamContainer>()
                    .WithViewContainer<TestViewContainer>())));

        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IViewContainerDefinition) &&
            d.ImplementationType == typeof(TestViewContainer) &&
            d.Lifetime == ServiceLifetime.Transient);
        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IEventStreamContainer) &&
            d.ImplementationType == typeof(TestEventStreamContainer) &&
            d.Lifetime == ServiceLifetime.Transient);
    }

    [Fact]
    public void UsingCosmosDbStorage_WhenViewContainerNotConfigured_DoesNotRegisterViewContainerMarker()
    {
        var services = new ServiceCollection();

        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingCosmosDbStorage(storage => storage
                    .WithConnectionString("test-connection-string")
                    .WithEventStreamContainer<TestEventStreamContainer>())));

        services.Should().NotContain(d => d.ServiceType == typeof(IViewContainerDefinition));
        services.Should().ContainSingle(d =>
            d.ServiceType == typeof(IEventStreamContainer) &&
            d.ImplementationType == typeof(TestEventStreamContainer));
    }

    [Fact]
    public void UsingCosmosDbStorage_WhenConnectionStringMissing_ThrowsValidationException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingCosmosDbStorage(storage => storage
                    .WithEventStreamContainer<TestEventStreamContainer>())));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*connection string*WithConnectionString*");
    }

    [Fact]
    public void UsingCosmosDbStorage_WhenDatabaseNameEmpty_ThrowsValidationException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingCosmosDbStorage(storage => storage
                    .WithConnectionString("test-connection-string")
                    .WithDatabaseName(" ")
                    .WithEventStreamContainer<TestEventStreamContainer>())));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*database name*WithDatabaseName*");
    }

    [Fact]
    public void UsingCosmosDbStorage_WhenEventStreamContainerMissing_ThrowsValidationException()
    {
        var services = new ServiceCollection();

        var act = () => services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingCosmosDbStorage(storage => storage
                    .WithConnectionString("test-connection-string")
                    .WithViewContainer<TestViewContainer>())));

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Event Stream Container*WithEventStreamContainer*");
    }

    [Fact]
    public void UsingCosmosDbStorage_WhenOptionsSupplied_PreservesCosmosJsonNetSerializerInstance()
    {
        var services = new ServiceCollection();
        var options = new CosmosClientOptions();
        var serializerType = typeof(CosmosStorageBuilder).Assembly
            .GetType("CascadeEsdm.Storage.CosmosDb.CosmosJsonNetSerializer")!;
        var serializer = (CosmosSerializer)Activator.CreateInstance(serializerType)!;
        options.Serializer = serializer;

        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingCosmosDbStorage(storage => storage
                    .WithConnectionString("test-connection-string")
                    .WithDatabaseName("custom-database")
                    .WithOptions(options)
                    .WithEventStreamContainer<TestEventStreamContainer>()
                    .WithViewContainer<TestViewContainer>())));

        options.Serializer.Should().BeSameAs(serializer);
    }

    [Fact]
    public void UsingCosmosDbStorage_WhenOptionsHaveNoSerializer_UsesCosmosJsonNetSerializer()
    {
        var services = new ServiceCollection();
        var options = new CosmosClientOptions();

        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingCosmosDbStorage(storage => storage
                    .WithConnectionString("test-connection-string")
                    .WithOptions(options)
                    .WithEventStreamContainer<TestEventStreamContainer>())));

        options.Serializer.Should().BeOfType<CosmosJsonNetSerializer>();
    }

    [Fact]
    public void UsingCosmosDbStorage_WhenCustomSerializerSupplied_PreservesExplicitSerializer()
    {
        var services = new ServiceCollection();
        var serializer = new CustomCosmosSerializer();
        var options = new CosmosClientOptions { Serializer = serializer };

        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infra => infra
                .UsingCosmosDbStorage(storage => storage
                    .WithConnectionString("test-connection-string")
                    .WithOptions(options)
                    .WithEventStreamContainer<TestEventStreamContainer>())));

        options.Serializer.Should().BeSameAs(serializer);
    }

    private sealed class CustomCosmosSerializer : CosmosSerializer
    {
        public override T FromStream<T>(Stream stream)
        {
            using (stream) {
                return System.Text.Json.JsonSerializer.Deserialize<T>(stream)!;
            }
        }

        public override Stream ToStream<T>(T input)
        {
            var stream = new MemoryStream();
            System.Text.Json.JsonSerializer.Serialize(stream, input);
            stream.Position = 0;
            return stream;
        }
    }

    public sealed class TestViewContainer : IViewContainerDefinition
    {
        public string Name => "test-views";
        public int TimeToLive => -1;
    }

    public sealed class TestEventStreamContainer : IEventStreamContainer
    {
        public string Name => "test-event-stream";
        public int TimeToLive => -1;
    }
}
