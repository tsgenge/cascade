# Cascade ESDM Composition Pattern

## Overview

The Cascade ESDM composition system uses a fluent builder pattern to provide a type-safe, intuitive way to configure your event-sourced application. The pattern enforces that all required infrastructure components are registered before the write model can be configured.

## Basic Usage

```csharp
services.AddCascadeEsdm(cascade => cascade
    .WithInfrastructure(infra => infra
        .UsingCosmosDbStorage(storage => storage
            .WithConnectionString(connectionString)
            .WithDatabaseName("cascade")
            .WithEventStreamContainer<EventStreamContainer>()
            .WithViewContainer<ViewsContainer>())
        .UsingAzureDistributedLocks(locks => locks
            .WithConnectionString(storageConnection))
        .UsingAzureTableStorage(s => s
            .WithConnectionString(storageConnection))            
        .UsingOpenTelemetry())
    .WithWriteModel(write => write
        .UsingExecutors(executors => executors
            .AddCommandExecutor<AddPersonExecutor>()
            .AddCommandExecutor<ChangePersonFirstNameExecutor>())
        .UsingAppliers(appliers => appliers
            .AddEventApplier<PersonAddedApplier>()
            .AddEventApplier<PersonFirstNameChangedApplier>())
        .UsingPolicies(policies => policies
            .AddPolicy<SendWelcomeEmailPolicy>()))
    .WithReadModel(read => read
        .UsingProjection(projection => projection
            .AddView<PersonView>())));
```

## Step-by-Step Breakdown

### 1. Entry Point

```csharp
services.AddCascadeEsdm(cascade => { ... })
```

This is the main entry point that creates a `CascadeBuilder` and allows you to configure the entire system.

### 2. Infrastructure Configuration

```csharp
cascade.WithInfrastructure(infra => { ... })
```

The infrastructure builder requires three components:
- **Storage Provider**: Where events and read models are stored
- **Distributed Lock Provider**: For handling concurrency
- **Telemetry Logger**: For observability

#### Storage Configuration

```csharp
infra.UsingCosmosDbStorage(storage => storage
    .WithConnectionString(connectionString)
    .WithDatabaseName("cascade")
    .WithEventStreamContainer<EventStreamContainer>()
    .WithViewContainer<ViewsContainer>())
```

- `WithConnectionString(string)`: **Required** - Cosmos DB connection string
- `WithDatabaseName(string)`: **Required** - Database name (defaults to "cascade")
- `WithEventStreamContainer<TContainer>()`: **Required** - Specifies the container for event streams
- `WithViewContainer<TContainer>()`: Optional for write-only endpoints, required before projection composition - Specifies the single container used for read-model views
- `WithOptions(CosmosClientOptions)`: Optional - Configure Cosmos client options

Event-stream containers implement `IEventStreamContainer`; view containers implement `IViewContainerDefinition`. Both marker interfaces inherit `IDocumentContainerDefinition`, and container types need a parameterless constructor.

#### Distributed Locks Configuration

```csharp
infra.UsingAzureDistributedLocks(locks => locks
    .WithConnectionString(connectionString))
```

- `WithConnectionString(string)`: **Required** - Azure Storage connection string for distributed locks

#### Telemetry Configuration

```csharp
infra.UsingApplicationInsights()
```

Registers OpenTelemetry-based logging with Application Insights.

#### SignalR Configuration (Optional)

```csharp
infra.UseSignalR(signalR => signalR
    .ConfigureSignalROptions(options => { ... }))
```

Configures SignalR for real-time view change notifications.

### 3. Write Model Configuration

```csharp
cascade.WithWriteModel(write => { ... })
```

After infrastructure is configured, you can register the write model components.

#### Register Command Executors

```csharp
write.UsingExecutors(executors => executors
    .AddCommandExecutor<TExecutor>()
    .AddCommandExecutor<TExecutor2>())
```

This registers:
- Command authorizers
- Aggregate factories and hydrators
- Event applier factories
- Event stream readers/writers
- Command handler decorators (logging, event writing, serialization)
- The specified command executors

#### Register Event Appliers

```csharp
write.UsingAppliers(appliers => appliers
    .AddEventApplier<TApplier>()
    .AddEventApplier<TApplier2>())
```

Registers the specified event appliers for handling events during aggregate hydration. `TEvent` and `TAggregate` are inferred via reflection from the applier's `IEventApplier<,>` interface.

| Method | Description |
|---|---|
| `AddEventApplier<TApplier>()` | Registers a single applier; `TEvent` and `TAggregate` are inferred via reflection |
| `AddEventAppliersFromAssembly<TExampleType>()` | Discovers and registers all `IEventApplier<,>` implementations in the assembly containing `TExampleType` |

#### Register Policies

```csharp
write.UsingPolicies(policies => policies
    .AddPolicy<SendWelcomeEmailPolicy>()
    .AddPoliciesFromAssembly<PersonAggregate>()
    .AddPoliciesFromNamespace<SendWelcomeEmailPolicy>())
```

This registers reactive policies that execute in response to domain events. Policies are resolved from DI and execute concurrently. See [Policies.md](Policies.md) for full details on implementing and dispatching policies.

To partition policies so that a named listener runs only its own set, pass a key to `UsingPolicies`. Policies in a keyed block are isolated to the matching keyed listener; the keyless block is the shared default pool:

```csharp
write.UsingPolicies(policies => policies                 // shared default pool
        .AddPolicy<SendWelcomeEmailPolicy>())
    .UsingPolicies("orders", policies => policies         // isolated "orders" partition
        .AddPolicy<OrderPolicy>())
```

See [Keyed Policy Partitions](Policies.md#keyed-policy-partitions) for the full semantics.

#### Register Policy Listener

To bridge an external message bus to the policy dispatcher, call `AddPolicyListener` after `UsingPolicies`. This requires an `IMessageReceiver` to be registered (e.g. via `UsingAzureServiceBusReceiver` on the infrastructure builder). `UsingPolicyListener` remains as a backwards-compatible alias for `AddPolicyListener`:

```csharp
write.AddPolicyListener()
```

Optionally override the serialisation settings or exception handler:

```csharp
write.AddPolicyListener(configure: listener => listener
    .WithSerialisationSettings(myCustomOptions)
    .WithExceptionHandler<MyExceptionHandler>())
```

Multiple listeners can be registered with named keys to listen to different topics/subscriptions:

```csharp
write.AddPolicyListener()                               // default — unnamed receiver + shared policy pool
    .AddPolicyListener("orders")                         // "orders" receiver + "orders" policy partition
    .AddPolicyListener("payments", l => l                // per-listener overrides
        .WithExceptionHandler<MyExceptionHandler>())
```

A named listener requires both a keyed `IMessageReceiver` and a keyed policy partition (`UsingPolicies("orders", ...)`) registered under the same key.

See [PolicyListener.md](PolicyListener.md) for full details on the policy listener, messaging abstractions, multiple listeners, and the Azure Service Bus infrastructure package.

#### Register Event Stream Publisher

To publish the persisted event stream to a message bus topic, call `AddEventStreamPublisher` after registering a storage provider that supplies an `IEventStreamFeed` (e.g. `UsingCosmosDbStorage`) and a messaging provider that supplies an `IMessageSender` (e.g. `UsingAzureServiceBusSender`). It reads `EventDocument`s from the event stream and sends each `EventEnvelope` to the configured topic:

```csharp
write.AddEventStreamPublisher(configure: publisher => publisher
    .WithTopic("domain-events"))
```

The topic can be a fixed name or resolved per envelope, and the session id defaults to `Subject.Value`:

```csharp
write.AddEventStreamPublisher(configure: publisher => publisher
    .WithTopic(envelope => envelope.Source.Aggregate)
    .WithSessionIdProvider(envelope => envelope.Subject.Value))
```

`AddEventStreamPublisher` can only be called once and validates that an event stream feed and an `IMessageSender` are registered.

See [EventStreamPublisher.md](EventStreamPublisher.md) for full details on the event stream publisher, the feed abstraction, delivery semantics, and feed implementations.

| Method | Description |
|---|---|
| `AddPolicy<TPolicy>()` | Registers a single policy |
| `AddPoliciesFromAssembly<TExampleType>()` | Discovers and registers all `IPolicy` implementations in the assembly containing `TExampleType` |
| `AddPoliciesFromNamespace<TExampleType>()` | Discovers and registers all `IPolicy` implementations in the namespace of `TExampleType` (and child namespaces) |

### 4. Read Model Configuration

```csharp
cascade.WithReadModel(read => read
    .UsingProjection(projection => projection
        .AddView<OrderView>()))
```

Registers the read model projections. `UsingProjection` requires a notification service to have been registered in `WithInfrastructure()` (e.g. via `UseSignalR`). View persistence uses the single `IViewContainerDefinition` implementation registered by infrastructure, normally Cosmos `WithViewContainer<TContainer>()`; zero or multiple view-container registrations fail during bootstrapping. Physical partition keys in that shared container are view-qualified so different view types cannot overwrite one another. Every added view must have exactly one concrete `ViewProfileConfiguration<TView>` implementation in the view's own assembly. Composition discovers and registers that configuration for projection mapping; zero or multiple configurations are collated across all added views and surfaced as one `AggregateException` during bootstrapping.

#### Register Views

| Method | Description |
|---|---|
| `AddView<TView>()` | Registers a single view using the infrastructure-selected view container |
| `AddView(Type viewType)` | Registers a single view from a runtime type |
| `AddViewsFromAssembly<TExampleType>()` | Discovers all `IView` implementations in the assembly containing `TExampleType` |

```csharp
read.UsingProjection(projection => projection
    .AddView<OrderView>()
    .AddView<OrderSummaryView>())
```

Or using assembly scanning:

```csharp
read.UsingProjection(projection => projection
    .AddViewsFromAssembly<OrderView>())
```

#### Register Projection Listener

To project messages published by the event stream publisher into read-model views, register an Azure Service Bus receiver factory in infrastructure and call `AddProjectionListener` after registering the views or custom `IViewProjector<TView>` services:

```csharp
services.AddCascadeEsdm(cascade => cascade
    .WithInfrastructure(infra => infra
        .UsingCosmosDbStorage(storage => storage
            .WithConnectionString(cosmosConnection)
            .WithDatabaseName("cascade")
            .WithEventStreamContainer<EventStreamContainer>()
            .WithViewContainer<ViewsContainer>())
        .UsingSignalRNotifications(signalR => signalR
            .WithConnectionString(signalRConnection)
            .WithHubName("views"))
        .UsingAzureServiceBusReceiverFactory(asb => asb
            .WithConnectionString(serviceBusConnection)
            .WithSessions()))
    .WithReadModel(read => read
        .UsingProjection(projection => projection
            .AddView<OrderView>())
        .AddProjectionListener(listener => listener
            .WithTopic("domain-events")
            .AddView<OrderView>())))
```

Every `AddView<TView>()` inside the projection listener creates one receiver on the same topic, using the view type name as its subscription unless a subscription name is supplied. Only one projection listener can be registered per endpoint. The listener uses the unkeyed receiver factory by default; use `UsingAzureServiceBusReceiverFactory(name, ...)` with `AddProjectionListener(name, ...)` when the projection connection or namespace must be selected from multiple keyed factories. See [ProjectionListener.md](ProjectionListener.md) for validation, settlement semantics, sessions, and custom transports.

## Container Definition Example

```csharp
public class EventStreamContainer : IEventStreamContainer
{
    public string Name => "eventstreams";
    public int TimeToLive => -1;
}

public class ViewsContainer : IViewContainerDefinition
{
    public string Name => "views";
    public int TimeToLive => -1;
}
```

## Validation

The system validates that all required infrastructure components are registered before allowing write model configuration. If any component is missing, an `InvalidOperationException` is thrown with a clear message indicating what's missing:

```
Missing required infrastructure components: Storage Provider, Distributed Lock Provider, Telemetry Logger, Event Stream Container. Ensure you have called the appropriate Use* methods on the infrastructure builder.
```

## Complete Example

```csharp
public void ConfigureServices(IServiceCollection services)
{
    services.AddCascadeEsdm(cascade => cascade
        .WithInfrastructure(infra => infra
            .UsingCosmosDbStorage(storage => storage
                .WithConnectionString(configuration.GetConnectionString("Cosmos"))
                .WithDatabaseName("myapp")
                .WithEventStreamContainer<EventStreamContainer>()
                .WithOptions(new CosmosClientOptions
                {
                    ConnectionMode = ConnectionMode.Direct,
                    ApplicationName = "MyApp"
                }))
            .UsingAzureDistributedLocks(locks => locks
                .WithConnectionString(configuration.GetConnectionString("AzureStorage")))
            .UsingApplicationInsights())
        .WithWriteModel(write => write
            .UsingExecutors(executors => executors
                .AddCommandExecutor<PlaceOrderExecutor>()
                .AddCommandExecutor<CancelOrderExecutor>())
            .UsingAppliers(appliers => appliers
                .AddEventApplier<OrderPlacedApplier>()
                .AddEventApplier<OrderCancelledApplier>())));
}
```

## Extensibility

### Adding New Storage Providers

Create an extension method on `InfrastructureBuilder`:

```csharp
public static class InfrastructureBuilderExtensions
{
    public static InfrastructureBuilder UseTableStorage(
        this InfrastructureBuilder builder,
        Action<TableStorageBuilder> configure)
    {
        var storageBuilder = new TableStorageBuilder(builder);
        configure(storageBuilder);
        
        storageBuilder.Build();
        
        return builder;
    }
}
```

### Adding New Lock Providers

```csharp
public static InfrastructureBuilder UseRedisLocks(
    this InfrastructureBuilder builder,
    Action<RedisLockBuilder> configure)
{
    var lockBuilder = new RedisLockBuilder(builder);
    configure(lockBuilder);
    
    lockBuilder.Build();
    
    return builder;
}
```

## Builder Pattern Flow

```
ServiceCollectionExtensions.AddCascadeEsdm()
  └── CascadeBuilder.WithInfrastructure()
        └── InfrastructureBuilder (validates required components)
              ├── UsingAzureServiceBusReceiver() → ServiceBusReceiverBuilder
              ├── UsingAzureServiceBusReceiver(name) → ServiceBusReceiverBuilder (named)
              ├── UsingAzureServiceBusReceiverFactory() → ServiceBusReceiverFactoryBuilder
              ├── UsingAzureServiceBusReceiverFactory(name) → ServiceBusReceiverFactoryBuilder (named)
              ├── ModelBuilder.WithWriteModel()
              │     └── WriteModelBuilder
              │           ├── UsingExecutors() → CommandExecutorBuilder
              │           ├── UsingAppliers() → EventApplierBuilder
              │           ├── UsingPolicies() → PolicyBuilder
              │           ├── AddPolicyListener() → PolicyListenerBuilder
              │           ├── UsingPolicyListener() → PolicyListenerBuilder (alias)
              │           └── AddEventStreamPublisher() → EventStreamPublisherBuilder
              └── ModelBuilder.WithReadModel()
                    └── ReadModelBuilder
                          ├── UsingProjection() → ProjectionBuilder
                          │     ├── AddView<TView>()
                          │     ├── AddView(Type viewType)
                          │     └── AddViewsFromAssembly<TExampleType>()
                          ├── AddProjectionListener() → ProjectionListenerBuilder
                          ├── AddProjectionListener(name) → ProjectionListenerBuilder (named receiver factory)
                          │     └── AddView<TView>(subscription?)
```

## Benefits

1. **Type Safety**: Generic constraints ensure correct types at compile time
2. **Discoverability**: IntelliSense guides through configuration steps
3. **Validation**: Missing components are caught early with clear error messages
4. **Flexibility**: Easy to plug in different infrastructure implementations
5. **Maintainability**: Clear separation between infrastructure and domain concerns
6. **Cannot Be Done Incorrectly**: The fluent API enforces the correct order and required components
