---
id: MRP-0005
title: Event Stream publisher — Cosmos change feed to Service Bus topic
mission: MB-0005@3
runbook: WR-cascade-dotnet@3
mission_runbook: none
mentorship: MP-MB-0005@1
mentorship_packs:
  - MP-cascade-core@3
resolutions: []
readiness: code-complete
pr: https://github.com/tsgenge/cascade/pull/42
risk_tier: medium
created: 2026-12-09
review_outcome: RR-0009
---

# MRP-0005: Event Stream publisher — Cosmos change feed to Service Bus topic

## Summary [core]

Code-complete pending human review. All 9 acceptance properties pass: `IEventStreamFeed<TDocument>` abstraction added to `SharedKernel.Abstractions`; `CosmosEventStreamFeed<TDocument>` implemented in `Storage.CosmosDb` on the Cosmos change feed (lease container `leases` auto-created, instance name per process); `EventStreamPublisher` hosted service + `AddEventStreamPublisher` fluent bootstrap in `WriteModel` with PolicyListener-style validation, single-registration guard, per-topic grouping, `Subject.Value` default session id, and `ForMessageBus()` default serialisation; 17 new unit tests + 1 functional test (independent CosmosClient insert → ASB receive asserting topic/body/`SessionId`) green. 577 tests, 0 failures; `build-local.ps1` green end-to-end.

## 1. Scope-to-proof map [core]

| Acceptance property | Check | Evidence | Status |
|---|---|---|---|
| AC-1 | Inspect abstraction + references | `SharedKernel.Abstractions/Infrastructure/Storage/IEventStreamFeed.cs` — generic over `IDocument`; `CosmosStorageBuilder` csproj diff shows no new edges; Storage.CosmosDb does not reference WriteModel | pass |
| AC-2 | Inspect Cosmos feed impl | `CosmosEventStreamFeed.cs` — `GetChangeFeedProcessorBuilder<TDocument>` + `WithLeaseContainer`/`WithInstanceName`; reuses DI `CosmosClient` + internal `CosmosOptions` + `IEventStreamContainer`; registered open-generic singleton in `CosmosStorageBuilder.Build()` | pass |
| AC-3 | Unit tests: DI resolution, missing deps, duplicate | `EventStreamPublisherBuilderTests` (8 tests): missing feed/sender/topic errors, keyed sender, duplicate call throws, hosted service resolves | pass |
| AC-4 | Unit tests: topic/session resolution + ordering; integration session assert | `EventStreamPublisherTests` (9 tests): order, topic grouping, default `Subject.Value` session, null-session, sender-throw propagation, empty batch, start/stop, log EventId; functional asserts `SessionId == Subject.Value` | pass |
| AC-5 | Unit test transient fault; redelivery rationale | `HandleBatch_WhenSenderThrows_PropagatesExceptionForRedelivery` — exception propagates so change-feed continuation is not checkpointed; Cosmos processor retries batch | pass |
| AC-6 | Inspect logging code | `EventStreamPublisher` — `LoggerMessage.Define` with dedicated `EventId(7000, "EventStreamFeedStarted")` at Information; per-batch `LogDebug` read/enqueued counts; asserted by `StartAsync_LogsFeedStartedEvent` | pass |
| AC-7 | Functional test: Cosmos insert → ASB receive | `FunctionalTests/EventStreamPublisherTests.EventStreamPublisher_Publishes_Cosmos_Document_To_ServiceBus_Topic` — independent `CosmosClient` + `CosmosJsonNetSerializer` writes `EventDocument` with write-model `PersonEaten`; raw `ServiceBusClient` session receiver asserts topic `event-stream`, `SessionId`, body deserialises via `ForMessageBus` to schema `PersonEaten` | pass |
| AC-8 | Unit test project results | 17 new unit tests green (9 publisher + 8 builder) | pass |
| AC-9 | C-1/C-2 green; netstandard2.1; no new deps; docs | Build 0 errors both TFMs; 577 tests pass; no new PackageReferences; `docs/EventStreamPublisher.md`, `CompositionUsage.md`, `README.md`, `ai-context/cascade-esdm.md` updated | pass |

## 2. Verification bundle [core]

| Check | Command | Result | Output |
|---|---|---|---|
| C-1 | `dotnet build --configuration Release` | 0 errors (netstandard2.1 + net10.0; pre-existing warnings only) | terminal |
| C-2 | `dotnet test --configuration Release --no-build` | 577 passed, 0 failed (Contracts 124, SharedKernel 13, ReadModel 59, EventExtractor 100, WriteModel 281 incl. Docker functional) | terminal |
| C-3 | `./build-local.ps1 -SkipTests` | Green — pack order + `UseProjectReferences=false` path verified; required clearing stale `1.0.0-local` packages from the local NuGet cache first (see §6) | terminal / `artifacts/*.nupkg` |
| C-4 | `./build-local.ps1` | Green — restore, build, tests (577 pass), pack in Package References (CI) mode; 9 packages created | terminal / `artifacts/*.nupkg` |

- **New tests added:** 17 unit (`UnitTests/EventStream/EventStreamPublisherTests` ×9, `UnitTests/Composition/EventStreamPublisherBuilderTests` ×8) + 1 functional (`FunctionalTests/EventStreamPublisherTests`) = 18 test cases.
- **Edge and failure cases covered:** missing feed/sender/topic guidance errors; duplicate registration; keyed sender resolution; empty batch; per-topic grouping; null session provider; sender exception propagation (redelivery); feed start/stop; custom `EventId` log.
- **csproj changes:** `tests/CascadeEsdm.WriteModel.Tests.csproj` gained a `ProjectReference` to `CascadeEsdm.OtherTestDomain` (write-model `PersonEaten` for AC-7) — test project only, triggers C-3 which is green. No shipped csproj changed; no new package-graph edges.
- **Relevant logs:** functional test ran against Testcontainers (`azure-cosmos-emulator`, `servicebus-emulator`); change-feed processor verified working on the emulator including lease-container creation.

## 3. Engineering hygiene evidence [core]

- **Lint / static analysis:** no new compiler warnings introduced (warning set matches baseline).
- **Change coherence:** touch set = `SharedKernel.Abstractions` (1 new file), `WriteModel` (publisher + builder + extension), `Storage.CosmosDb` (feed + builder line), `WriteModel.Tests` (unit + functional + env + config + csproj), docs. `Messaging.AzureServiceBus` untouched as predicted.
- **Style adherence:** file-scoped namespaces, explicit constructors (record positional params unavailable on netstandard2.1 — `PendingMessage` is a class), guard clauses, `PolicyListenerBuilder` validation style, FluentAssertions + xUnit + NSubstitute per MP-cascade-core@3#R-5.

## 4. Rationale and trade-offs [core]

- **What was done:** implemented the approved conceptual plan end-to-end — feed abstraction in abstractions, publisher + fluent bootstrap in WriteModel, Cosmos change-feed implementation in Storage.CosmosDb.
- **Why this approach:** push-style `IEventStreamFeed<TDocument>` mirroring `IMessageReceiver` fits the Cosmos change-feed processor's push model and keeps `Storage.CosmosDb` free of a WriteModel reference; open-generic DI registration lets the publisher resolve `IEventStreamFeed<EventDocument>` without CosmosDb knowing the document type; auto-registration of the feed inside `CosmosStorageBuilder.Build()` keeps enabling fluent with zero extra knobs (the publisher remains the opt-in).
- **Alternatives considered and why rejected:** pull-based/`IAsyncEnumerable` feed (rejected — change feed is push-based; would need a channel and more machinery); non-generic feed yielding `IDocument` (rejected — loses type safety, forces casts in the publisher); opt-in `WithEventStreamFeed()` knob on `CosmosStorageBuilder` (rejected — unnecessary; nothing resolves the feed without the publisher); duplicate `AddEventStreamPublisher` silently ignored (rejected — loud `InvalidOperationException` is clearer and matches builder validation style); `Environment.ProcessId` for the processor instance name (rejected — unavailable on netstandard2.1; `MachineName-Guid` used instead).
- **Divergence from conceptual plan:** none material — all choices inside the §7 autonomy envelope and recorded in CP-MB-0005.

## 5. Plan ledger [extend]

| Conceptual plan checkpoint | Executed | Divergence | Rationale / RR |
|---|---|---|---|
| 1. Abstractions + hosted service + fluent bootstrap compile; validation; single registration | Yes | none | — |
| 2. Cosmos change-feed impl compiles; deserialises `EventDocument` | Yes | lease container + instance name made explicit (SDK 3.64 requires both) | recorded in CP-MB-0005 |
| 3. Unit tests green | Yes | none | — |
| 4. Integration test green | Yes | none | — |
| 5. C-1/C-2 green; C-3 (csproj touched); C-4 at S-4 | Yes | none | — |

## 6. Exploration archive [extend]

| Experiment / approach | Outcome | Key measurement | Pointer |
|---|---|---|---|
| `GetChangeFeedProcessorBuilder` without lease config | Failed — `InvalidOperationException`: lease store + instance name required | build/test error | `CosmosEventStreamFeed.cs` |
| `WithLeaseContainer` + auto `leases` container (`/id`) + `WithInstanceName` | Works — processor runs on Cosmos emulator, checkpoints in `leases` | AC-7 functional test pass | `CosmosEventStreamFeed.cs`, CP-MB-0005 |
| C-3 pack verification first run | Failed — `IEventStreamFeed`/`IMessageSender` unresolved in package mode | stale `1.0.0-local` packages in `~/.nuget/packages` shadowed fresh local-feed nupkgs | cleared cache; rerun green |
| `Environment.ProcessId` instance name | Failed — CS0117 on netstandard2.1 | compile error | `CosmosEventStreamFeed.cs` |
| Positional `record` for internal `PendingMessage` | Failed — CS0518 `IsExternalInit` on netstandard2.1 | compile error | `EventStreamPublisher.cs` |

## 7. Machine-readable manifest [extend]

```yaml
evidence:
  - id: E-1
    type: test-run
    pointer: terminal — `dotnet test --configuration Release --no-build` (577 passed, 0 failed)
    access: internal
  - id: E-2
    type: test-run
    pointer: terminal — filtered run: 17 unit + 1 functional EventStreamPublisher tests all pass
    access: internal
  - id: E-3
    type: log
    pointer: terminal — `./build-local.ps1` full pipeline green, 9 nupkgs in artifacts/
    access: internal
  - id: E-4
    type: log
    pointer: CP-MB-0005 — S-1 decision table + Cosmos SDK 3.64 findings
    access: internal
```

## 8. Audit trail [extend]

- **Mission Brief:** MB-0005@3
- **Workflow Runbook:** WR-cascade-dotnet@3
- **Mission Runbook:** none
- **Mentorship Packs:** MP-MB-0005@1, derived from MP-cascade-core@3
- **Resolution Records:** none
- **Consultation Request Packs raised:** none (no T-n triggers fired; all decisions inside the §7 autonomy envelope)
- **Key tool outputs / logs / traces:** CP-MB-0005 decision table and check results; branch `mb-0005-event-stream-listener`

## 9. Risk and rollout plan [core]

- **Blast radius:** additive public API only — `IEventStreamFeed<TDocument>` (new interface), `AddEventStreamPublisher`/`EventStreamPublisherBuilder` (new fluent surface). No existing signatures, registrations, or wire/persisted formats changed. `UsingCosmosDbStorage` gains one extra DI registration (open-generic feed) that is inert unless the publisher is added.
- **Backward compatibility:** fully opt-in; existing bootstrap calls unchanged. `netstandard2.1` + `net10.0` both build clean; package-graph verified via C-3 (Contracts still referenced explicitly only by SharedKernel.Abstractions).
- **Rollout steps:** merge PR → packages publish via `publish-packages.yml` on release.
- **Rollback plan:** revert merge commit; the `leases` container created in consumer Cosmos databases is a harmless empty container if the feature is never enabled (it is only created when the publisher starts).
- **Open risks:** change-feed processor behaviour under sustained ASB outage relies on Cosmos lease expiry for redelivery — standard at-least-once semantics, no data loss, possible duplicates (documented). Lease container name `leases` is conventional; a consumer database already using `leases` for another processor family is compatible (processor name prefixes leases) but worth noting in review.

## 10. Compliance, access, and retention notes [extend]

- **Access control / redaction:** emulator/testcontainer connection strings only; no secrets in code or config.
- **Data-handling constraints:** event payloads flow Cosmos → ASB unchanged in content (re-serialised with `ForMessageBus` schema type names); no new data exposure beyond what the bus already carries for `PolicyListener` consumers.
- **Retention expectations:** standard repo artifacts/CI retention.

## 11. Integration readiness and timing [extend]

- **Dependencies:** none new — `Microsoft.Azure.Cosmos` 3.64, `Azure.Messaging.ServiceBus`, `Microsoft.Extensions.Hosting.Abstractions` already referenced.
- **Compatibility notes:** verified against `UseProjectReferences` both ways (C-3/C-4); stale `1.0.0-local` NuGet cache can shadow fresh local-feed packages — clear `~/.nuget/packages/cascadeesdm.*` before pack verification when API surface changes.
- **Recommended sequencing:** land independently; first public consumer docs already updated (R-8).
- **Flags:** none.
