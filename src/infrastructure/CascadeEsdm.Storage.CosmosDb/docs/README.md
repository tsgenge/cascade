# CascadeEsdm.Storage.CosmosDb

Azure Cosmos DB event stream, projection persistence, and continuous-paging read-model query provider for the [Cascade ESDM](https://github.com/tsgenge/cascade) framework.

## Installation

```bash
dotnet add package CascadeEsdm.Storage.CosmosDb
```

## Usage

Register the provider in infrastructure before composing projections or queries:

```csharp
services.AddCascadeEsdm(cascade => cascade
    .WithInfrastructure(infrastructure => infrastructure
        .UsingCosmosDbStorage(cosmos => cosmos
            .WithConnectionString(connectionString)
            .WithDatabaseName("cascade")
            .WithEventStreamContainer<EventStreamContainer>()
            .WithViewContainer<ViewsContainer>()))
    .WithReadModel(read => read
        .UsingProjection(projection => projection.AddView<MyView>())
        .UsingQuerying(querying => querying
            .AddViewQuery<MyView, MyFilter, MySingleQuery, NotifyingPageResult<MyView>, MyQueryConfiguration>(
                registration => registration.WithNotifications()))));
```

Cosmos query storage supports continuous paging with provider continuation tokens. Indexed paging requests fail with `QueryCapabilityException` before execution. Filter values are parameterised; consumers configure logical model properties rather than Cosmos SQL or document paths.

The view container must use `/partitionKey` as its partition-key path. Multi-field deterministic ordering requires matching composite indexes for the configured ordering followed by the key tiebreaker, normally `/view/name` then `/view/id` for name-ordered views. The provider's physical view document type is internal; application code works with `IView` payloads only.

## Documentation

For full documentation, conventions, and examples: [github.com/tsgenge/cascade](https://github.com/tsgenge/cascade)
