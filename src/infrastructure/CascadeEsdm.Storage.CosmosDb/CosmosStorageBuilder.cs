using CascadeEsdm.SharedKernel.Composition;
using CascadeEsdm.SharedKernel.Infrastructure.Storage;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.DependencyInjection;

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

        _infraBuilder.Services.AddSingleton<CosmosOptions>(_ => new CosmosOptions { DatabaseName = _databaseName });

        _options = _options ?? new CosmosClientOptions
        {
            ConnectionMode = ConnectionMode.Direct,
            CosmosClientTelemetryOptions = new CosmosClientTelemetryOptions { DisableDistributedTracing = false }
        };

        if (_options.Serializer is not CosmosJsonNetSerializer)
            _options.Serializer = new CosmosJsonNetSerializer();

        _infraBuilder.Services.AddSingleton(_ => new CosmosClient(_connectionString, _options));
        _infraBuilder.Services.AddGeneric(typeof(IPartitionedContainer<>), typeof(CosmosDbContainer<>));
        _infraBuilder.Services.AddGeneric(typeof(IPagedContainer<>), typeof(CosmosDbContainer<>));
        _infraBuilder.Services.AddSingletonGeneric(typeof(IEventStreamFeed<>), typeof(CosmosEventStreamFeed<>));
        _infraBuilder.Services.AddTransient(typeof(IEventStreamContainer), _eventStreamContainerType);
        if (_viewContainerType != null)
            _infraBuilder.Services.AddTransient(typeof(IViewContainerDefinition), _viewContainerType);
    }
}