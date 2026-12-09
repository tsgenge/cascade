# Event Stream Listener

## Overview

The event stream listener bridges the Cosmos DB event stream container to an external message bus. It runs as an `IHostedService` that watches the container written by `EventStreamWriter<>` (the `IEventStreamContainer`-designated container) via the Cosmos DB **change feed**, and publishes each `EventDocument`'s `EventEnvelope` to a designated Azure Service Bus topic.

This is the write-side counterpart to the [policy listener](PolicyListener.md): where `AddPolicyListener` consumes bus messages into the policy dispatcher, `AddEventStreamListener` publishes persisted domain events out to the bus for downstream consumers.

Delivery is **at-least-once**: if publishing a batch fails, the change-feed continuation is not checkpointed and the documents are redelivered.

## Concepts

| Term | Description |
|---|---|
| **IEventStreamFeed\<TDocument\>** | Transport-agnostic feed abstraction (`CascadeEsdm.SharedKernel.Infrastructure.Storage`) that pushes batches of `IDocument`s to a handler — `StartAsync`/`StopAsync`, mirroring `IMessageReceiver` |
| **EventStreamListener** | The `IHostedService` in `CascadeEsdm.WriteModel` that serialises each envelope and sends it via `IMessageSender` |
| **CosmosEventStreamFeed\<TDocument\>** | The `CascadeEsdm.Storage.CosmosDb` implementation backed by the Cosmos DB change feed processor |
| **Lease container** | A `leases` container (partition key `/id`) created automatically in the same Cosmos database to track change-feed progress |

## How It Works

```
Cosmos DB change feed (IEventStreamContainer-designated container)
    │
    ▼
CosmosEventStreamFeed<TDocument>  (ChangeFeedProcessor, "leases" container)
    │  IReadOnlyList<TDocument> batches
    ▼
EventStreamListener.HandleBatchAsync
    │  per document: serialise Envelope → Message
    │  resolve topic + session id per envelope
    │  group by topic (order preserved)
    ▼
IMessageSender.SendBatchAsync(topic, messages, optionsResolver)
    │
    ▼
Azure Service Bus topic (SessionId = Subject.Value by default)
```

On startup the listener logs a dedicated `EventId` (`7000`) recording that the feed reader has started, and each processed batch emits a verbose log with the counts read and enqueued.

## Composition

`UsingCosmosDbStorage` automatically registers `IEventStreamFeed<>` (open generic) implemented by `CosmosEventStreamFeed<>`. `AddEventStreamListener` on the `WriteModelBuilder` registers the hosted service and validates its dependencies:

```csharp
services.AddCascadeEsdm(cascade => cascade
    .WithInfrastructure(infra => infra
        .UsingCosmosDbStorage(storage => storage
            .WithConnectionString(cosmosConnection)
            .WithDatabaseName("cascade")
            .WithEventStreamContainer<EventStreamContainer>())
        .UsingAzureDistributedLocks(locks => locks
            .WithConnectionString(storageConnection))
        .UsingAzureServiceBusSender(asb => asb
            .WithConnectionString(serviceBusConnection)))
    .WithWriteModel(write => write
        .UsingExecutors(executors => executors
            .AddCommandsFromAssembly<OrderAggregate>())
        .UsingAppliers(appliers => appliers
            .AddEventAppliersFromAssembly<OrderAggregate>())
        .AddEventStreamListener(configure: listener => listener
            .WithTopic("domain-events"))));
```

### Validation

`AddEventStreamListener` throws an `InvalidOperationException` at startup when:

- `IEventStreamFeed<>` is not registered — call `UsingCosmosDbStorage` first
- `IMessageSender` is not registered — call `UsingAzureServiceBusSender` first (with the matching name for named listeners)
- No topic is configured — call `WithTopic`
- `AddEventStreamListener` is called more than once — only one event stream listener can run per application

### Options

| Method | Description |
|---|---|
| `WithTopic(string)` | Fixed topic name for all envelopes |
| `WithTopic(Func<EventEnvelope, string>)` | Resolve the topic per envelope |
| `WithSessionIdProvider(Func<EventEnvelope, string?>)` | Resolve the session id per envelope; default is `envelope.Subject.Value`. Return `null`/empty for no session |
| `WithSerialisationSettings(JsonSerializerOptions)` | Override the bus payload serialisation; default is `DefaultSerialisationSettings.ForMessageBus()` |

The optional `name` argument selects a keyed `IMessageSender` (e.g. `AddEventStreamListener("orders", ...)`) for applications with multiple Service Bus connections. The feed itself is always the single registered `IEventStreamContainer` stream.

## Serialisation

Two different `$type` encodings apply on the two hops, by design:

- **Cosmos document** → the event payload `$type` is the write-model/domain assembly-qualified name (`UsingTypeQualifiedName`, via `CosmosJsonNetSerializer`).
- **Service Bus message body** → the event payload `$type` is the schema assembly name produced by `ForMessageBus()` (`SchemaTypeNameMapper`), matching what `PolicyListener` and other bus consumers expect.

## Delivery Semantics

- **At-least-once.** A failed send propagates out of the batch handler, so the change-feed continuation is not checkpointed and the documents are redelivered. Downstream consumers must tolerate duplicates.
- **Ordering.** Documents are sent in the order received within each change-feed batch; change-feed ordering is preserved per partition, and `Subject.Value` (the session id) groups events for the same aggregate.
- **Single instance.** Exactly one `IHostedService` is registered; duplicate `AddEventStreamListener` calls throw.

## Cosmos DB Notes

- The feed reuses the `CosmosClient` registered by `UsingCosmosDbStorage`, so the Cascade serialisation settings (`CosmosJsonNetSerializer`) apply to change-feed deserialization automatically.
- The change-feed processor requires a lease container. The feed creates a conventional `leases` container (partition key `/id`) in the same database on start if it does not exist, and checkpoints progress there — surviving restarts without republishing.
- No additional configuration values are required beyond the existing `UsingCosmosDbStorage` settings.
