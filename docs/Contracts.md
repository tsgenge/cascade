# Contracts

`CascadeEsdm.Contracts` is the dependency-free contract layer of the Cascade ESDM framework. It contains everything needed to produce, transmit, and serialise commands and events — and nothing else.

Reference this package alone when you need to implement event/command transmission (for example a message-bus publisher or subscriber) without taking a dependency on the ESDM machinery (`SharedKernel`, `WriteModel`, `ReadModel`).

## Package contents

| Namespace | Contents |
|---|---|
| `CascadeEsdm.Contracts.Commands` | `ICommand`, `ICommandEnvelope`, `ICommandEnvelope<TCommand>`, `CommandEnvelope`, `CommandEnvelope<TCommand>` |
| `CascadeEsdm.Contracts.Events` | `IDomainEvent`, `EventEnvelope` |
| `CascadeEsdm.Contracts.ValueObjects` | `IValueObject`, `IValueObject<T>`, `Subject`, `EventSource`, `ClientChannel`, `Tenant` |
| `CascadeEsdm.Contracts.Security` | `AuthenticatedContext`, `UserIdentity`, `Claim` |
| `CascadeEsdm.Contracts.Extensions` | `ToGuid()` string extension |
| `CascadeEsdm.Contracts.Serialisation` | `DefaultSerialisationSettings`, `PolymorphicTypeConverter`, `SerialisationTypeNameResolver`, `SchemaTypeNameMapper`, `ValueObjectConverter` |

The assembly has **zero project references** — it targets `netstandard2.1` and `net10.0` using only the BCL and `System.Text.Json`.

## Dependency graph

```
CascadeEsdm.Contracts (base — no dependencies)
    ↓
CascadeEsdm.SharedKernel.Abstractions
    ↓
CascadeEsdm.SharedKernel
    ↓
CascadeEsdm.WriteModel.Abstractions → CascadeEsdm.WriteModel
```

Every other package depends on `CascadeEsdm.Contracts` transitively.

## Aggregate-coupled helpers

Two helpers that need `IAggregateRoot` deliberately live **outside** Contracts so the assembly stays dependency-free:

- `Subject.ForAggregate(aggregate, ...)` instance overloads are exposed as `ToSubject()` extension methods on `IAggregateRoot` in `CascadeEsdm.SharedKernel.Aggregates` (`CascadeEsdm.SharedKernel.Abstractions`). The generic `Subject.ForAggregate<TAggregate>(id)` overload does not require `IAggregateRoot` and remains in Contracts.
- `ICommandEnvelope.CreateEvent(@event, aggregate)` is exposed as an extension method in `CascadeEsdm.Contracts.Commands` (implemented in `CascadeEsdm.WriteModel.Abstractions`). The sequence-number overload `CreateEvent<TAggregate>(@event, seqId)` remains on the envelope itself and is marked obsolete for back-compatibility.

## Serialisation

`DefaultSerialisationSettings` provides the shared `System.Text.Json` options used across the framework:

- `UsingTypeQualifiedName()` — assembly-qualified `$type` names (storage).
- `ReplacingWithCustomAssemblyName(name)` — rewrites the assembly component.
- `ForMessageBus()` — rewrites write-model type names to their `.Schema` assembly equivalents via `SchemaTypeNameMapper`, so consumers only need the generated schema package.

Type-name encoding rules are shared, not per-consumer — see [Events.md](Events.md) and [EventExtractor.md](EventExtractor.md).

## Related Conventions

- [Commands](Commands.md)
- [Events](Events.md)
- [Value Objects](ValueObjects.md)
- [Event Extractor](EventExtractor.md)
