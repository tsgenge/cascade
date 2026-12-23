using System.Collections.ObjectModel;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using CascadeEsdm.Storage.CosmosDb;
using DotNet.Testcontainers.Builders;
using Microsoft.Azure.Cosmos;
using Testcontainers.CosmosDb;
using CascadeEsdm.ReadModel.Tests.FunctionalTests.Querying;

namespace CascadeEsdm.ReadModel.Tests.FunctionalTests.Environment;

public sealed class CosmosContainerFixture : IAsyncLifetime
{
    public const string DatabaseName = "cascade";

    private readonly CosmosDbContainer _container = new CosmosDbBuilder("mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator:latest")
        .WithWaitStrategy(Wait.ForUnixContainer()
            .UntilHttpRequestIsSucceeded(
                request => request
                    .ForPort(8081)
                    .ForPath("/_explorer/emulator.pem")
                    .UsingTls()
                    .UsingHttpMessageHandler(new HttpClientHandler
                    {
                        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                    }),
                strategy => strategy.WithTimeout(TimeSpan.FromMinutes(3))))
        .Build();
    public CosmosClient Client { get; private set; } = null!;
    public string ConnectionString { get; private set; } = string.Empty;
    public CosmosClientOptions ClientOptions { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        ConnectionString = _container.GetConnectionString().Replace("AccountEndpoint=http:", "AccountEndpoint=https:");
        ClientOptions = new CosmosClientOptions
        {
            ConnectionMode = ConnectionMode.Gateway,
            HttpClientFactory = () => new HttpClient(new HttpsUriRewriter(_container.Hostname, _container.GetMappedPublicPort(8081))),
            Serializer = new CosmosJsonNetSerializer()
        };
        Client = new CosmosClient(ConnectionString, ClientOptions);

        var database = (await Client.CreateDatabaseIfNotExistsAsync(DatabaseName)).Database;
        var viewContainer = new ContainerProperties(ConformanceViewContainer.ContainerName, "/partitionKey");
        viewContainer.IndexingPolicy.CompositeIndexes.Add(new Collection<CompositePath>
        {
            new() { Path = "/view/name", Order = CompositePathSortOrder.Ascending },
            new() { Path = "/view/id", Order = CompositePathSortOrder.Ascending }
        });
        await database.CreateContainerIfNotExistsAsync(viewContainer);
        await database.CreateContainerIfNotExistsAsync(
            new ContainerProperties(ConformanceEventStreamContainer.ContainerName, "/partitionKey"));

        await ProjectionSeedHarness.SeedCosmosAsync(ConnectionString, ClientOptions);
    }


    private sealed class HttpsUriRewriter : DelegatingHandler
    {
        private readonly string _hostname;
        private readonly ushort _port;

        public HttpsUriRewriter(string hostname, ushort port)
            : base(new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, _, _, _) => true })
        {
            _hostname = hostname;
            _port = port;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.RequestUri = new UriBuilder(Uri.UriSchemeHttps, _hostname, _port, request.RequestUri!.PathAndQuery).Uri;
            return base.SendAsync(request, cancellationToken);
        }
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        await _container.DisposeAsync();
    }
}

internal sealed class ConformanceViewContainer : IViewContainerDefinition
{
    public const string ContainerName = "views";

    public string Name => ContainerName;
    public int TimeToLive => -1;
}

internal sealed class ConformanceEventStreamContainer : IEventStreamContainer
{
    public const string ContainerName = "event-stream";

    public string Name => ContainerName;
    public int TimeToLive => -1;
}

[CollectionDefinition("Cosmos emulator")]
public sealed class CosmosEmulatorCollection : ICollectionFixture<CosmosContainerFixture>
{
}
