using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;

namespace CascadeEsdm.Storage.CosmosDb;

internal class CosmosEventStreamFeed<TDocument> : IEventStreamFeed<TDocument>
    where TDocument : class, IDocument
{
    private const string LeaseContainerId = "leases";

    private readonly CosmosClient _client;
    private readonly CosmosOptions _options;
    private readonly IEventStreamContainer _eventStreamContainer;
    private readonly ILogger<CosmosEventStreamFeed<TDocument>> _logger;
    private ChangeFeedProcessor? _processor;

    public CosmosEventStreamFeed(CosmosClient client, CosmosOptions options,
        IEventStreamContainer eventStreamContainer, ILogger<CosmosEventStreamFeed<TDocument>> logger)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _eventStreamContainer = eventStreamContainer ?? throw new ArgumentNullException(nameof(eventStreamContainer));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task StartAsync(Func<IReadOnlyList<TDocument>, CancellationToken, Task> handler,
        CancellationToken cancellationToken)
    {
        if (handler == null)
            throw new ArgumentNullException(nameof(handler));

        var database = _client.GetDatabase(_options.DatabaseName);
        var container = database.GetContainer(_eventStreamContainer.Name);

        var leaseContainer = (await database.CreateContainerIfNotExistsAsync(
                new ContainerProperties(LeaseContainerId, "/id"))).Container;

        _processor = container
            .GetChangeFeedProcessorBuilder<TDocument>(
                $"{typeof(TDocument).Name}-feed",
                async (_, changes, token) => await handler(changes.ToList(), token))
            .WithLeaseContainer(leaseContainer)
            .WithInstanceName($"{Environment.MachineName}-{Guid.NewGuid():N}")
            .Build();

        await _processor.StartAsync();
        _logger.LogInformation("Cosmos change feed processor started for container '{ContainerName}'.",
            _eventStreamContainer.Name);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_processor is not null)
            await _processor.StopAsync();
    }
}
