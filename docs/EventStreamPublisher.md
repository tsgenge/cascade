# Event Stream Publisher

## Overview

The event stream publisher bridges the persisted event stream to an external message bus. It runs as an `IHostedService` that reads `EventDocument`s from the event stream via an `IEventStreamFeed` and publishes each document's `EventEnvelope` to a designated message bus topic through `IMessageSender`.

This is the write-side counterpart to the [policy listener](PolicyListener.md): where `AddPolicyListener` consumes bus messages into the policy dispatcher, `AddEventStreamPublisher` publishes persisted domain events out to the bus for downstream consumers — policies today, and more likely view projectors or other read-side subscribers in future.

Delivery is **at-least-once**: if publishing a batch fails, the feed does not checkpoint progress and the documents are redelivered.

## Concepts

| Term | Description |
|---|---|
| **IEventStreamFeed\<TDocument\>** | Feed abstraction (`CascadeEsdm.SharedKernel.Infrastructure.Storage`) that pushes batches of `IDocument`s to a handler — `StartAsync`/`StopAsync`, mirroring `IMessageReceiver`. Storage providers supply the implementation |
| **EventStreamPublisher** | The `IHostedService` in `CascadeEsdm.WriteModel` that serialises each envelope and sends it via `IMessageSender` |
| **IMessageSender** | Transport-agnostic interface for sending messages to a bus topic (e.g. `AzureServiceBusSender`) |

## How It Works

```
Event stream (via IEventStreamFeed<TDocument>)
    │  IReadOnlyList<TDocument> batches
    ▼
EventStreamPublisher.HandleBatchAsync
    │  per document: serialise Envelope → Message
    │  resolve topic + session id per envelope
    │  group by topic (order preserved)
    ▼
IMessageSender.SendBatchAsync(topic, messages, optionsResolver)
    │
    ▼
Message bus topic (SessionId = Subject.Value by default)
```

On startup the publisher logs a dedicated `EventId` (`7000`) recording that the feed reader has started, and each processed batch emits a verbose log with the counts read and enqueued.

## Composition

The feed is supplied by the storage provider — `UsingCosmosDbStorage` registers `IEventStreamFeed<>` automatically. The sender is supplied by the messaging provider — `UsingAzureServiceBusSender` registers `IMessageSender`. `AddEventStreamPublisher` on the `WriteModelBuilder` registers the hosted service and validates its dependencies:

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
        .AddEventStreamPublisher(configure: publisher => publisher
            .WithTopic("domain-events"))));
```

### Validation

`AddEventStreamPublisher` throws an `InvalidOperationException` at startup when:

- `IEventStreamFeed<>` is not registered — the storage provider must supply an event stream feed (e.g. `UsingCosmosDbStorage`)
- `IMessageSender` is not registered — call the messaging provider's sender registration first (e.g. `UsingAzureServiceBusSender`, with the matching name for named publishers)
- No topic is configured — call `WithTopic`
- `AddEventStreamPublisher` is called more than once — only one event stream publisher can run per application

### Options

| Method | Description |
|---|---|
| `WithTopic(string)` | Fixed topic name for all envelopes |
| `WithTopic(Func<EventEnvelope, string>)` | Resolve the topic per envelope |
| `WithSessionIdProvider(Func<EventEnvelope, string?>)` | Resolve the session id per envelope; default is `envelope.Subject.Value`. Return `null`/empty for no session |
| `WithSerialisationSettings(JsonSerializerOptions)` | Override the bus payload serialisation; default is `DefaultSerialisationSettings.ForMessageBus()` |

The optional `name` argument selects a keyed `IMessageSender` (e.g. `AddEventStreamPublisher("orders", ...)`) for applications with multiple bus connections. The feed itself is always the single registered event stream.

## Serialisation

The bus payload is serialised with `DefaultSerialisationSettings.ForMessageBus()` by default, so the event payload `$type` is the schema assembly name — matching what `PolicyListener` and other bus consumers expect. Use `WithSerialisationSettings` to override.

Note that the `$type` encoding on the bus differs from the one used inside the storage provider's own document format (e.g. Cosmos documents carry the write-model assembly-qualified name). Each hop uses the encoding its consumers expect — do not change either.

## Delivery Semantics

- **At-least-once.** A failed send propagates out of the batch handler, so the feed does not checkpoint progress and the documents are redelivered. Downstream consumers must tolerate duplicates.
- **Ordering.** Documents are sent in the order received within each batch; the session id (`Subject.Value` by default) groups events for the same aggregate.
- **Single instance.** Exactly one `IHostedService` is registered; duplicate `AddEventStreamPublisher` calls throw.

## Feed Implementations

`IEventStreamFeed<TDocument>` is the extension point: any storage technology that can expose the event stream as a push-style batch feed can implement it. The storage provider registers its implementation; `AddEventStreamPublisher` is agnostic to which one is present.

### Cosmos DB (current implementation)

`UsingCosmosDbStorage` registers `CosmosEventStreamFeed<TDocument>` as the open-generic `IEventStreamFeed<>`. It reads the `IEventStreamContainer`-designated container via the Cosmos DB change feed:

- The feed reuses the `CosmosClient` registered by `UsingCosmosDbStorage`, so the provider's serialisation settings apply to change-feed deserialization automatically.
- The change-feed processor requires a lease container for checkpoints. The feed creates a conventional `leases` container (partition key `/id`) in the same database on start if it does not exist — surviving restarts without republishing.
- No additional configuration values are required beyond the existing `UsingCosmosDbStorage` settings.
