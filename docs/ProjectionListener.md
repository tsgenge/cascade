# Projection Listener

## Overview

The projection listener bridges a message bus topic to the read-model projectors. It runs as a single `IHostedService` that hosts one `IMessageReceiver` per registered view. All receivers listen to the same topic — normally the topic configured on the [event stream publisher](EventStreamPublisher.md) — while each receiver uses a unique subscription for the view it projects.

When a message arrives, the listener deserialises it as an `EventEnvelope`, resolves the scoped `IViewProjector<TView>` for that receiver's view, invokes `ProjectAsync`, and settles the message according to the projection outcome.

## How It Works

```
Event stream publisher topic
    │
    ├── subscription for ViewA ──► IMessageReceiver ──► IViewProjector<ViewA>
    │
    └── subscription for ViewB ──► IMessageReceiver ──► IViewProjector<ViewB>
```

The transport-neutral receiver creation abstraction is `IMessageReceiverFactory`. The Azure Service Bus package provides the factory implementation; other transports can supply their own implementation without changing the read model.

## Composition

Register the receiver factory in the infrastructure builder, then add the projection listener to the read model. Register projectors as usual before adding the listener — normally through `UsingProjection`, although custom `IViewProjector<TView>` registrations are also valid.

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
            .AddView<OrderView>()
            .AddView<OrderSummaryView>())
        .AddProjectionListener(listener => listener
            .WithTopic("domain-events")
            .AddView<OrderView>()
            .AddView<OrderSummaryView>())));
```

`WithTopic` should name the same topic passed to `AddEventStreamPublisher`. Cosmos projection storage is selected in infrastructure with `WithViewContainer<TContainer>()`, so `UsingProjection` view registration does not name a container.

The default factory registration is unkeyed. When an endpoint uses multiple Service Bus namespaces or connections, register the projection factory with a name and pass the matching name to the listener:

```csharp
services.AddCascadeEsdm(cascade => cascade
    .WithInfrastructure(infra => infra
        .UsingAzureServiceBusReceiverFactory("projection", asb => asb
            .WithConnectionString(projectionServiceBusConnection)
            .WithSessions()))
    .WithReadModel(read => read
        .AddProjectionListener("projection", listener => listener
            .WithTopic("domain-events")
            .AddView<OrderView>())));
```

### Sessions

The event stream publisher uses `envelope.Subject.Value` as the message session id by default. If the subscriptions require sessions, configure the receiver factory with `WithSessions()`:

```csharp
infra.UsingAzureServiceBusReceiverFactory(asb => asb
    .WithConnectionString(serviceBusConnection)
    .WithSessions()
    .WithSessionIdleTimeout(TimeSpan.FromMinutes(5))
    .WithMaxAutoLockRenewalDuration(TimeSpan.FromMinutes(10)))
```

Session idle timeout and maximum lock renewal duration have the same defaults as the existing single-receiver Azure Service Bus builder when not specified.

## View Registration and Subscriptions

Each view is added independently:

```csharp
read.AddProjectionListener(listener => listener
    .WithTopic("domain-events")
    .AddView<OrderView>()
    .AddView<OrderSummaryView>("order-summary-projection"))
```

- `AddView<TView>()` uses the view type name as the subscription name.
- `AddView<TView>(subscription)` uses the supplied subscription name.
- Subscription names are case-insensitively unique within the listener.
- Adding the same view type twice throws an `InvalidOperationException`.
- Reusing a subscription name throws an `InvalidOperationException`.
- At least one view and one topic are required.
- `AddProjectionListener` can only be called once for an endpoint; a second call throws an `InvalidOperationException`.
- `AddProjectionListener` uses the unkeyed `IMessageReceiverFactory` by default; `AddProjectionListener(name, ...)` uses the keyed factory registered with `UsingAzureServiceBusReceiverFactory(name, ...)` or an equivalent custom transport registration.

The Azure Service Bus topic must already contain subscriptions matching the configured names. The listener does not create broker entities.

## Message Processing

By default, message bodies are deserialised with `DefaultSerialisationSettings.ForMessageBus()`, matching the event stream publisher and policy listener. Override this only when the publishing side uses compatible settings:

```csharp
read.AddProjectionListener(listener => listener
    .WithTopic("domain-events")
    .WithSerialisationSettings(customOptions)
    .AddView<OrderView>())
```

For each message, the listener creates a dependency-injection scope before resolving `IViewProjector<TView>`. This keeps scoped projection stores and other dependencies aligned with the existing read-model lifecycle.

Projected rows use the view-qualified physical partition keys described in [Read Model partitions](ReadModel.md#physical-partition-keys). The listener does not add another partition or subscription transformation; because partition-scoped notification groups derive from the physical partition key, those groups are view-specific.

## Settlement Semantics

| Outcome or failure | Message action |
|---|---|
| `Success` | Complete |
| `Stale` | Complete |
| `NotApplicable` | Complete |
| `RecordNotFound` | Complete |
| `Faulted` | Dead-letter |
| `Replay` | Dead-letter |
| Deserialisation, projector resolution, or projector execution exception | Dead-letter |

`Replay` is dead-lettered by this listener because replay orchestration is not currently implemented. `Faulted` and `Replay` dead-letter reasons identify the projection outcome. Exceptions are passed through the existing receiver settlement pipeline, so the dead-letter reason includes the projection-listener context and the thrown exception chain produced by `DeadLetterMessageFormatter`.

Each view has an independent receiver and subscription. A failure in one view's projector does not prevent another view's receiver from processing its own copy of the same published event.

Delivery remains at-least-once end-to-end. Projectors should continue to tolerate duplicate events through their normal sequence handling.

## Custom Transports

Implement and register `IMessageReceiverFactory` to use a different transport:

```csharp
public interface IMessageReceiverFactory
{
    IMessageReceiver CreateReceiver(string topic, string subscription);
}
```

The factory must create an independent receiver for every topic/subscription pair requested by the listener. Register the implementation before calling `AddProjectionListener`; use a keyed registration when the listener is configured with a matching name.
