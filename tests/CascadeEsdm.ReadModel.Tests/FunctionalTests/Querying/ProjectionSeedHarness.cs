using CascadeEsdm.Contracts.Events;
using CascadeEsdm.Contracts.Security;
using CascadeEsdm.Contracts.ValueObjects;
using CascadeEsdm.ReadModel.Composition;
using CascadeEsdm.ReadModel.Infrastructure;
using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Tests.FunctionalTests.Environment;
using CascadeEsdm.ReadModel.ValueObjects;
using CascadeEsdm.ReadModel.Views;
using CascadeEsdm.SharedKernel.Infrastructure.Concurrency;
using CascadeEsdm.Storage.CosmosDb;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests.Querying;

internal static class ProjectionSeedHarness
{
    public static async Task SeedSqlServerAsync(string connectionString)
    {
        var services = CreateBaseServices();
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infrastructure => infrastructure
                .UsingSqlServerStorage(sql => sql.WithConnectionString(connectionString)))
            .WithReadModel(read => read
                .UsingProjection(projection => projection.AddView<ProviderConformanceView>())));
        services.AddSingleton<IViewSequenceStore<ProviderConformanceView>, InMemoryViewSequenceStore<ProviderConformanceView>>();

        await using var provider = services.BuildServiceProvider();
        await SeedAsync(provider);
    }

    public static async Task SeedCosmosAsync(string connectionString, CosmosClientOptions clientOptions)
    {
        var services = CreateBaseServices();
        services.AddCascadeEsdm(cascade => cascade
            .WithInfrastructure(infrastructure => infrastructure
                .UsingCosmosDbStorage(cosmos => cosmos
                    .WithConnectionString(connectionString)
                    .WithDatabaseName(CosmosContainerFixture.DatabaseName)
                    .WithOptions(clientOptions)
                    .WithEventStreamContainer<ConformanceEventStreamContainer>()
                    .WithViewContainer<ConformanceViewContainer>()))
            .WithReadModel(read => read
                .UsingProjection(projection => projection.AddView<ProviderConformanceView>())));
        services.AddSingleton<IViewSequenceStore<ProviderConformanceView>, InMemoryViewSequenceStore<ProviderConformanceView>>();

        await using var provider = services.BuildServiceProvider();
        await SeedAsync(provider);
    }

    private static ServiceCollection CreateBaseServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton(Substitute.For<IViewNotificationService>());
        services.AddSingleton(Substitute.For<IDistributedLockProvider>());
        return services;
    }

    private static async Task SeedAsync(ServiceProvider provider)
    {
        using var scope = provider.CreateScope();
        var projector = scope.ServiceProvider.GetRequiredService<IViewProjector<ProviderConformanceView>>();
        foreach (var row in ProviderConformanceRows.Create()) {
            var subject = new Subject(row.Id, "ProviderConformanceAggregate");
            var envelope = new EventEnvelope(
                new EventSource("ProviderConformanceTests", Guid.NewGuid(), "AddProviderConformanceItem"),
                subject,
                AuthenticatedContext.Empty,
                ClientChannel.Empty,
                new ProviderConformanceItemAdded(row.Id, row.AlternateKey, row.Name, row.Description, row.Count,
                    row.OptionalCount, row.Amount, row.Active, row.RelatedId, row.Tags),
                1);

            var result = await projector.ProjectAsync(envelope);
            if (result.Outcome != ProjectionOutcome.Success)
                throw new InvalidOperationException($"Projection seeding failed with outcome {result.Outcome}.");
        }
    }

    private sealed class InMemoryViewSequenceStore<TView> : IViewSequenceStore<TView>
        where TView : IView
    {
        private readonly Dictionary<string, Sequence> _sequences = new(StringComparer.Ordinal);

        public Task<Sequence> GetLastSequenceAsync(Subject subject)
        {
            return Task.FromResult(_sequences.TryGetValue(subject.Value, out var sequence)
                ? sequence
                : Sequence.Initial(subject));
        }

        public Task SaveAsync(Sequence sequence)
        {
            _sequences[sequence.Subject.Value] = sequence;
            return Task.CompletedTask;
        }
    }
}
