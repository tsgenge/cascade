using CascadeEsdm.ReadModel.Projecting;
using CascadeEsdm.ReadModel.Querying;
using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CascadeEsdm.Storage.CosmosDb;

public class CosmosStorageBuilder
{
    private readonly InfrastructureBuilder _infraBuilder;
    private string _connectionString = string.Empty;
    private string _databaseName = "cascade";
    private Type? _eventStreamContainerType;
    private Type? _viewContainerType;
    private CosmosClientOptions? _options;

    internal CosmosStorageBuilder(InfrastructureBuilder infraBuilder)
    {
        _infraBuilder = infraBuilder ?? throw new ArgumentNullException(nameof(infraBuilder));
    }

    public CosmosStorageBuilder WithEventStreamContainer<TContainer>()
        where TContainer : IEventStreamContainer, new()
    {
        _eventStreamContainerType = typeof(TContainer);

        return this;
    }

    public CosmosStorageBuilder WithViewContainer<TContainer>()
        where TContainer : IViewContainerDefinition, new()
    {
        _viewContainerType = typeof(TContainer);

        return this;
    }

    public CosmosStorageBuilder WithConnectionString(string connectionString)
    {
        _connectionString = connectionString;
        return this;
    }

    public CosmosStorageBuilder WithDatabaseName(string databaseName)
    {
        _databaseName = databaseName;
        return this;
    }

    public CosmosStorageBuilder WithOptions(CosmosClientOptions options)
    {
        _options = options;
        return this;
    }

    internal void Build()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
            throw new InvalidOperationException("CosmosDB connection string is required, use WithConnectionString()");
        if (string.IsNullOrWhiteSpace(_databaseName))
            throw new InvalidOperationException("CosmosDB database name is required, use WithDatabaseName()");
        if (_eventStreamContainerType == null)
            throw new InvalidOperationException("Set the Event Stream Container using WithEventStreamContainer()");

        var cosmosOptions = new CosmosOptions { DatabaseName = _databaseName };
        _infraBuilder.Services.AddSingleton(cosmosOptions);
        _infraBuilder.Services.AddSingleton<IOptions<CosmosOptions>>(Options.Create(cosmosOptions));

        _options = _options ?? new CosmosClientOptions
        {
            ConnectionMode = ConnectionMode.Direct,
            CosmosClientTelemetryOptions = new CosmosClientTelemetryOptions { DisableDistributedTracing = false }
        };

        if (_options.Serializer == null)
            _options.Serializer = new CosmosJsonNetSerializer();

        _infraBuilder.Services.AddSingleton(_ => new CosmosClient(_connectionString, _options));
        _infraBuilder.Services.AddGeneric(typeof(IPartitionedContainer<>), typeof(CosmosDbContainer<>));
        _infraBuilder.Services.AddGeneric(typeof(IPagedContainer<>), typeof(CosmosDbContainer<>));
        _infraBuilder.Services.AddGeneric(typeof(IQueryStorage<>), typeof(CosmosQueryStorage<>));
        _infraBuilder.Services.AddGeneric(typeof(IViewProjectionPersistence<>), typeof(CosmosViewProjectionPersistence<>));
        _infraBuilder.Services.AddSingletonGeneric(typeof(IEventStreamFeed<>), typeof(CosmosEventStreamFeed<>));
        _infraBuilder.Services.AddTransient(typeof(IEventStreamContainer), _eventStreamContainerType);
        if (_viewContainerType != null)
            _infraBuilder.Services.AddTransient(typeof(IViewContainerDefinition), _viewContainerType);
    }
}