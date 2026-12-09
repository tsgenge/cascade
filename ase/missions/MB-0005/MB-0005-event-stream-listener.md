---
id: MB-0005
title: Event Stream listener — Cosmos change feed to Service Bus topic
version: 3
status: done
owner: Tim Genge
approver: Tim Genge
approved: 2026-12-09
risk_tier: medium       # medium: public API additions across shipped packages (WriteModel, Storage.CosmosDb); no persisted/wire-format change to existing surfaces
mentorship: ase/missions/MB-0005/mentorship/MP-MB-0005.md
mentorship_packs:
  - MP-cascade-core@3
runbook: WR-cascade-dotnet@3
mission_runbook: none
continuity_pack: ase/missions/MB-0005/continuity/CP-MB-0005.md
resolutions: []
created: 2026-12-09
---

# MB-0005: Event Stream listener — Cosmos change feed to Service Bus topic

## 1. Goal and intent [core]

- **Objective:** Add a hosted-service option that lets package consumers plug in an Event Stream listener. The listener watches the Cosmos container written by `EventStreamWriter<>` (the `IEventStreamContainer`-designated container), reads new `EventDocument`s via the Cosmos DB change feed, and publishes each document's `EventEnvelope` to a designated Azure Service Bus topic — default session id `Subject.Value`, in the order received. Bootstrap is fluent and hierarchical, consistent with existing components (`IEventStreamContainer`, `UsingCosmosDbStorage`, `UsingAzureServiceBusSender`, `AddPolicyListener`).
- **User value:** adopters get an opt-in, configuration-free-ish bridge from the write-side event stream container to ASB, enabling downstream consumers (e.g. the existing policy-listener pipeline, which already deserialises `EventEnvelope` message bodies) without writing bespoke change-feed code.
- **Non-goals:**
  - No changes to `EventStreamWriter<>`, `EventStreamReader<>`, `EventDocument`, `EventEnvelope`, or any persisted/wire format.
  - No `IConfiguration`/appsettings binding — configuration stays fluent (`WithConnectionString` etc.), consistent with every existing component.
  - No receiver-side changes; no new external NuGet dependencies (`Microsoft.Azure.Cosmos`, `Azure.Messaging.ServiceBus`, `Microsoft.Extensions.Hosting.Abstractions` are already referenced where needed).
  - No package publish, version bump, or release work.
  - No reviving of the stale, out-of-solution `tests/CascadeEsdm.Infrastructure.Tests/` directory.
  - No exactly-once semantics — at-least-once with redelivery on failure is the contract.
- **Non-negotiable constraints:**
  - Architecture decided by human at drafting: the hosted service and its abstractions live **inside `CascadeEsdm.WriteModel`** (alongside `PolicyListener`); the Cosmos change-feed implementation lives in **`CascadeEsdm.Storage.CosmosDb`**; the ASB send path reuses the existing **`IMessageSender`/`AzureServiceBusSender`** in `CascadeEsdm.Messaging.AzureServiceBus`. No new projects.
  - The reading `CosmosClient` must use the Cascade serialisation options (`CosmosJsonNetSerializer` / `DefaultSerialisationSettings`) so the polymorphic `EventEnvelope.Event` payload deserialises correctly — in practice this means reusing the `CosmosClient` already registered by `UsingCosmosDbStorage`, not constructing a second client.
  - Cosmos connection string, database name, and event-stream container identity come from the existing `UsingCosmosDbStorage` registration; Service Bus connection string comes from the existing `UsingAzureServiceBusSender` registration. If a genuinely separate configuration value is determined to be required (beyond fluent options on the new builders), escalate before implementing.
  - Message body is the serialised `EventEnvelope` using `DefaultSerialisationSettings.ForMessageBus()` (EventExtractor schema type names) unless the consumer overrides serialisation settings — matching what `PolicyListener` consumes.
  - Serialisation rules verified against code (human direction at drafting): Cosmos documents store the event payload `$type` as the **runtime (write-model/domain) assembly-qualified name** via `CosmosJsonNetSerializer`/`UsingTypeQualifiedName()`; the bus payload `$type` is the **schema name** produced by `SchemaTypeNameMapper.RewriteToSchemaTypeName` (the EventExtractor `.Schema` namespace/assembly convention). The listener MUST reuse these existing settings — no new events, no fudged serialisation. If the approved ACs cannot be satisfied with the existing test event pair (`CascadeEsdm.OtherTestDomain` ↔ `CascadeEsdm.OtherTestDomain.Schema`), raise a Consultation Request Pack instead of inventing events or serializers.
  - `netstandard2.1` compatibility preserved in shipped code (MP-cascade-core@3#R-3).
  - `UseProjectReferences`/`$(CascadeVersion)` dual-reference pattern holds for any touched csproj (MP-cascade-core@3#R-7).
  - Public API additions stay within the surface approved in this brief (T-2 boundary). Docs updates per R-8 are in scope (unlike MB-0002).

## 2. Conceptual plan [core]

- **Strategy:** Introduce a small feed abstraction (e.g. `IEventStreamFeed` — async stream/batches of `IDocument`, or equivalent) in `CascadeEsdm.SharedKernel.Abstractions` so `CascadeEsdm.Storage.CosmosDb` can implement it without taking a dependency on `CascadeEsdm.WriteModel` (where `EventDocument` lives). Preferred: no new package-graph edges. In `CascadeEsdm.WriteModel`, add an `IHostedService` (e.g. `EventStreamListener`) plus a fluent `WriteModelBuilder` extension (e.g. `AddEventStreamListener`) that validates dependencies in the style of `PolicyListenerBuilder` (meaningful `InvalidOperationException` naming the missing registration and the call that provides it). The listener pulls `EventDocument`s from the feed, serialises each `Envelope` with the configured `JsonSerializerOptions` (default `ForMessageBus()`), resolves the target topic (fixed name or `Func<EventEnvelope, string>` factory), resolves the session id (`Subject.Value` default or `Func<EventEnvelope, string>` override), and sends via `IMessageSender` (`SendBatchAsync` with a per-message `MessageOptions` resolver supports per-event sessions; grouping by resolved topic preserves per-topic ordering). In `CascadeEsdm.Storage.CosmosDb`, implement the feed on top of the Cosmos DB change feed processor (`GetChangeFeedProcessorBuilder` or equivalent in Microsoft.Azure.Cosmos 3.64) over the container named by the registered `IEventStreamContainer`, using the singleton `CosmosClient` and `CosmosOptions`. Exactly one `IHostedService` registration for this listener (singleton; guard against duplicates). On start, log a custom `ILogger` event (dedicated `EventId`) that the event feed reader has started; per batch, a verbose (`LogDebug`-level or lower) message with counts read/enqueued.
- **Checkpoints:**
  1. Abstractions + hosted service + fluent bootstrap compile; builder validation errors guide correct call ordering; exactly one hosted service registered.
  2. Cosmos change-feed implementation compiles against the registered `CosmosClient`/`CosmosOptions`/`IEventStreamContainer`; deserialises `EventDocument` correctly.
  3. Unit tests green: bootstrap validation, topic/session resolution, transient-error/retry behaviour, ordering, single-registration.
  4. Integration test green: independent `CosmosClient` (Cascade serializer) inserts an `EventDocument`; the listener publishes it; raw ASB receiver asserts topic, body deserialises to a valid `EventEnvelope`, and `SessionId == Subject.Value`.
  5. `dotnet build` + `dotnet test` green (C-1, C-2); C-3 if csproj/packaging touched; C-4 at S-4 (medium tier).
- **Slow-mode triggers / decision boundaries:**
  - Change feed requires a lease container in the Cosmos database. Default to a conventional derived name created/managed by the change-feed processor; expose an override on the Cosmos builder only if needed. If a *required* separate configuration value emerges that existing Cosmos configuration cannot supply → stop, escalate (T-4 / human).
  - Any need to modify `EventDocument`, `EventEnvelope`, `EventStreamWriter`, storage formats, or the `IMessageSender` contract → stop, CRP.
  - If the feed abstraction cannot avoid a new package-graph edge (e.g. Storage.CosmosDb → WriteModel) without violating layering, weigh alternatives per WR §4 and record the decision; a new edge is allowed but must be justified and verified via C-3.
  - Exact public API names/shapes (builder method names, option types, delegate signatures, `EventId` value) → agent decides within §3/§5, records in Continuity Pack.
  - ASB entity requirements in `service-bus-config.json` (dedicated topic; whether the test subscription needs `RequiresSession`) → agent decides, dedicated entities only.

## 3. Success criteria [core]

- **In scope:** `src/write/CascadeEsdm.WriteModel/` (new listener hosted service, feed abstraction consumption, builder extension, composition); `src/shared/CascadeEsdm.SharedKernel.Abstractions/` (feed abstraction only, if placed there); `src/infrastructure/CascadeEsdm.Storage.CosmosDb/` (change-feed implementation + builder wiring); `src/infrastructure/CascadeEsdm.Messaging.AzureServiceBus/` (only if a gap in `IMessageSender` is found — expected: none); `tests/CascadeEsdm.WriteModel.Tests/` unit + functional tests and `service-bus-config.json`; docs per R-8 (`docs/`, `README.md`, `src/tools/CascadeEsdm.AIContext/ai-context/cascade-esdm.md` if composition surface is documented there).
- **Out of scope:** items under §1 non-goals; receiver behavior; new projects/packages; publish/versioning; `CascadeEsdm.Infrastructure.Tests`.
- **Acceptance properties:**
  - AC-1: A feed abstraction exists (location per §2 strategy — `SharedKernel.Abstractions` preferred) that yields the event-stream documents to the WriteModel listener without `CascadeEsdm.Storage.CosmosDb` referencing `CascadeEsdm.WriteModel`.
  - AC-2: `CascadeEsdm.Storage.CosmosDb` implements the feed via the Cosmos DB change feed over the `IEventStreamContainer`-designated container, reusing the DI-registered `CosmosClient` (Cascade serialisation) and `CosmosOptions`; enabling is fluent and consistent with `UsingCosmosDbStorage`/`CosmosStorageBuilder` conventions.
  - AC-3: A `WriteModelBuilder` extension registers the listener as `IHostedService`; it validates that the feed and `IMessageSender` are registered, throwing guidance `InvalidOperationException`s in the `PolicyListenerBuilder` style when called out of order; repeated/duplicate registration cannot produce more than one running listener.
  - AC-4: For each change-feed batch, the listener deserialises `EventDocument`s (valid `EventEnvelope` payload), serialises the envelope for the bus (default `DefaultSerialisationSettings.ForMessageBus()`), resolves topic per envelope (fixed name or factory) and session id (`Subject.Value` default, overridable per envelope), and sends in received order via `IMessageSender`.
  - AC-5: Resilience — transient Cosmos/ASB faults are retried; a failed send/batch does not advance the change-feed continuation, so documents are redelivered; the hosted service survives faults and keeps processing subsequent batches.
  - AC-6: On start the listener logs a custom `ILogger` event (dedicated `EventId`, not a plain string message) recording that the event feed reader has started; each processed batch emits a verbose log with counts of events read and enqueued.
  - AC-7: Integration test (functional tests, `SharedContainerFixture`): an independent `CosmosClient` configured with the Cascade serialisation options (`CosmosJsonNetSerializer`/`UsingTypeQualifiedName`) writes an `EventDocument` directly to the event-stream container (not via `EventStreamWriter`) containing an `EventEnvelope` whose `Event` is `PersonEaten` — write-model `CascadeEsdm.OtherTestDomain...PersonEaten` preferred (proves the write-model→schema rewrite end-to-end; requires the `OtherTestDomain` ProjectReference noted in §4), schema `CascadeEsdm.OtherTestDomain.Schema...PersonEaten` acceptable fallback; the listener publishes it; a raw `Azure.Messaging.ServiceBus` receiver asserts the message lands on the dedicated topic, `SessionId` equals `Subject.Value`, and the body carries the schema `$type` for `PersonEaten` (assert via raw JSON `$type` or deserialisation with `ForMessageBus` settings — the schema assembly is loaded via `TestDomain`).
  - AC-8: Unit tests cover bootstrap validation (missing feed/sender → guidance errors; duplicate registration), topic-name factory and session-id provider resolution, transient-error handling/retry, and send ordering.
  - AC-9: `dotnet build` and `dotnet test` green; `netstandard2.1` compatibility preserved; no new external NuGet dependencies; docs updated for the new public API per MP-cascade-core@3#R-8.
- **Preconditions:** branch `mb-0005-event-stream-listener` checked out from `develop`; Docker available for testcontainers; baseline `dotnet build`/`dotnet test` green.
- **Postconditions:** consumers can opt in via fluent bootstrap to publish event-stream documents to ASB with session support; at-least-once delivery with redelivery on failure; single hosted service instance; docs reflect the new surface.
- **Budgets:** none specified.

## 4. Curated context [core]

- **Key files / modules:**
  - Write side: `src/write/CascadeEsdm.WriteModel/EventStream/{EventStreamWriter.cs,EventDocument.cs,EventStreamReader.cs}`; `src/write/CascadeEsdm.WriteModel/Composition/{WriteModelBuilderExtensions.cs,PolicyListenerBuilder.cs}`; `src/write/CascadeEsdm.WriteModel/Policies/PolicyListener.cs` (hosted-service + serialised-envelope precedent)
  - Contracts: `src/contracts/CascadeEsdm.Contracts/Events/EventEnvelope.cs`; `src/contracts/CascadeEsdm.Contracts/ValueObjects/Subject.cs` (`Subject.Value`); `src/contracts/CascadeEsdm.Contracts/Serialisation/DefaultSerialisationSettings.cs` (`UsingTypeQualifiedName()` for storage, `ForMessageBus()` for bus — schema type names via `SchemaTypeNameMapper`)
  - Cosmos: `src/infrastructure/CascadeEsdm.Storage.CosmosDb/{CosmosStorageBuilder.cs,CosmosContainer.cs,CosmosJsonNetSerializer.cs,CosmosOptions.cs,InfrastructureBuilderExtensions.cs}`; `IEventStreamContainer`/`IDocumentContainerDefinition` in `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Storage/`
  - Messaging: `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Messaging/{IMessageSender.cs,Message.cs,MessageOptions.cs,SessionId.cs}`; `src/infrastructure/CascadeEsdm.Messaging.AzureServiceBus/{AzureServiceBusSender.cs,ServiceBusSenderBuilder.cs,InfrastructureBuilderExtensions.cs}` (`SendBatchAsync` already supports a per-message `MessageOptions` resolver → per-event `SessionId`)
  - Composition root: `src/shared/CascadeEsdm.SharedKernel/Composition/{InfrastructureBuilder.cs,CascadeBuilder.cs,WriteModelBuilder.cs}`
  - Tests: `tests/CascadeEsdm.WriteModel.Tests/FunctionalTests/Environment/{SharedContainerFixture.cs,IntegrationEnvironment.cs,service-bus-config.json,EventStreamContainer.cs,WriteContext.cs}`; examples `ServiceBusSenderTests.cs`, `PolicyListeningTests.cs`; unit tests under `tests/CascadeEsdm.WriteModel.Tests/UnitTests/Composition/`
- **Architectural boundaries:** `EventDocument`/`EventEnvelope` are WriteModel/Contracts types; `IEventStreamContainer` is a marker interface whose implementation supplies `Name`/`TimeToLive`; `CosmosOptions` (database name) is `internal` to Storage.CosmosDb — the feed implementation lives in the same assembly so it can use it; `CosmosStorageBuilder.Build()` forces `CosmosJsonNetSerializer` unless the user supplied one, and registers `CosmosClient` as a singleton.
- **Known gotchas:**
  - `IEventStreamContainer` is registered as `AddTransient(typeof(IEventStreamContainer), containerType)` — resolve an instance to read `Name`; `CosmosDbContainer<T>` obtains the raw `Container` via `CosmosClient` + `CosmosOptions.DatabaseName` + `new TContainer().Name`.
  - `EventDocument` partition key comes from `IAggregatePartitionLocator.GetPartition(subject)`; documents for the same `Subject` share a partition, so change-feed order per partition preserves per-session ordering — relevant because `Subject.Value` is the session id.
  - The event payload `$type` differs by hop, verified in code: **Cosmos document** → write-model/domain AQN (`UsingTypeQualifiedName`, default `CosmosJsonNetSerializer`); **ASB message body** → schema AQN (`ForMessageBus` → `SchemaTypeNameMapper`). The deserialised `EventEnvelope.Event` on the Cosmos side is therefore the write-model type (resolvable because the host loads the domain assemblies); consumers of the bus see schema types. This decoupling is intentional (see `docs/EventExtractor.md`, `DefaultSerialisationSettings.ForMessageBus` remarks, `SerialisationTypeNameResolver` error text "Make sure Schema packages are up to date!").
  - Existing test event pair (use these — do NOT create new events): write-model `CascadeEsdm.OtherTestDomain.Domain.Monsters.Events.PersonEaten` ↔ schema `CascadeEsdm.OtherTestDomain.Schema.Domain.Monsters.Events.PersonEaten` (and `TestThingHappened` likewise). `CascadeEsdm.Contracts.UnitTests/Serialisation/SerialisationTypeEncodingTests.cs` proves the `ForMessageBus` rewrite for this pair. `CascadeEsdm.WriteModel.Tests` currently references `CascadeEsdm.TestDomain` (which references `OtherTestDomain.Schema`) but NOT `CascadeEsdm.OtherTestDomain` itself — using the write-model side in a functional test requires adding a `ProjectReference` to `CascadeEsdm.OtherTestDomain` in `CascadeEsdm.WriteModel.Tests.csproj` (touch set already covers it; triggers C-3); using the schema type directly requires no csproj change.
  - `service-bus-config.json` entities are shared across the whole functional-test collection; new entities must be dedicated to these tests.
  - `PolicyListenerBuilder.Build()` throws `InvalidOperationException` naming the missing prior call — mirror that guidance style for the new builder.
  - Cosmos change feed processor needs a lease container; verify SDK auto-creation behaviour and emulator support during implementation (CosmosDb testcontainer is the official emulator image).
  - `MessageOptions.SessionId` is a `SessionId` value object (`IValueObject<string>`); `AzureServiceBusSender` maps it to `ServiceBusMessage.SessionId`.
- **Mentorship Packs in scope:** `ase/missions/MB-0005/mentorship/MP-MB-0005.md` (sources: MP-cascade-core@3)
- **Domains / change classes:** event-streaming, messaging, infrastructure, integration-testing; hosted-service, public-api-addition, test-coverage
- **Mentorship rules relied on:** MP-cascade-core@3#R-1, R-3, R-5, R-6, R-7, R-8, R-9 (invariants); R-2, R-4 carried where they bind (record/VO shapes if new public types are added; serialisation settings reuse)
- **Workflow Runbook entry point:** WR-cascade-dotnet@3
- **Examples to follow:** `PolicyListenerBuilder`/`PolicyListener` (hosted service + fluent validation + `IHostedService` registration); `CosmosStorageBuilder`/`ServiceBusSenderBuilder` (`With*` fluent options, `Build()` guard clauses); `ServiceBusSenderTests` + `PolicyListeningTests` (emulator usage, raw ASB receivers per MB-0002 precedent); `WriteContext`/`OnlyPartitioningEnvironment` (environment composition).
- **Data model notes:** `EventDocument { Id: Guid, PartitionKey: string, Envelope: EventEnvelope }` (`IDocument`); `EventEnvelope { Id, Source, Subject, Type, SecurityContext, Channel, Event: IDomainEvent, Sequence, Time }`; `Subject.Value` is the formatted subject string used as default `SessionId`; `IMessageSender.SendAsync(topic, Message, MessageOptions?, ct)` / `SendBatchAsync(topic, messages, optionsResolver, ct)`.
- **Resuming from:** n/a

## 5. Implementation guidance [extend]

- **Preferred patterns:** value objects/options as immutable `record`s; guard clauses in constructors; `LoggerMessage`/`EventId`-based custom log events (check neighbouring logging code for the established style); mirror `PolicyListenerBuilder` validation and `CosmosStorageBuilder`/`ServiceBusSenderBuilder` fluent `With*` naming; feed abstraction returning batches (or async sequence) sized for change-feed batches; per-topic grouping before `SendBatchAsync` to preserve ordering and batch efficiency.
- **Areas to avoid:** do not modify `EventStreamWriter`/`EventDocument`/`EventEnvelope`/storage formats; do not add `IConfiguration` binding; do not create a second `CosmosClient` bypassing the registered one; do not couple tests to internal WriteModel types beyond what neighbouring tests already do; do not weaken assertions.
- **Do-not-touch APIs:** `IMessageSender`, `IMessageReceiver`, `Message`, `MessageOptions`, `SessionId`, `IPartitionedContainer`/`IPagedContainer`, `IPolicyDispatcher`, `EventStreamWriter`, `EventStreamReader`, `CosmosDbContainer`.
- **Compatibility constraints:** new public API only; existing registrations and bootstrap calls must keep working unchanged (listener is opt-in). `netstandard2.1` surface only in shipped code.
- **Security constraints:** connection strings come only from test fixture/fluent config; no secrets in code or config; `Subject.Value`/envelope data is not sensitive beyond existing event payload handling.

## 6. Validation plan and evidence obligation [core]

| Acceptance property | Check method | Required evidence |
|---|---|---|
| AC-1 | Inspect abstraction + references; confirm no Storage.CosmosDb → WriteModel edge | File list; csproj diff |
| AC-2 | Inspect Cosmos feed implementation; confirm change-feed API, container resolution, serializer | File list; code pointers in Continuity Pack |
| AC-3 | Unit tests: DI resolution, missing-dependency errors, duplicate registration | Test names/results |
| AC-4 | Unit tests: topic/session resolution + ordering with fakes; integration assertion on session id | Test names/results |
| AC-5 | Unit tests simulating transient faults; integration redelivery behaviour where feasible | Test names/results; retry/redelivery rationale |
| AC-6 | Inspect logging code for custom `EventId` + verbose counts; test or manual verification | Code pointer; log sample if captured |
| AC-7 | Functional test: independent CosmosClient insert → ASB receive → assert topic/body/sessionId | Test name/result |
| AC-8 | Unit test project results | Test names/results |
| AC-9 | WR-cascade-dotnet C-1, C-2; C-3 if csproj/packaging changed; C-4 at S-4; docs diff | Check output; docs diff |

- **Required checks / test tiers:** WR-cascade-dotnet C-1 (build) and C-2 (tests) at S-3 — functional tests require Docker; C-3 if any csproj/packaging file changes; C-4 (`./build-local.ps1`) at S-4 per medium risk tier.

## 7. Autonomy envelope [core]

- **Allowed decisions:**
  - Exact public API shape within the approved surface: feed abstraction name/location (SharedKernel.Abstractions preferred), listener class name, builder extension name, options/delegate signatures (`Func<EventEnvelope, string>` factories/providers or equivalent), `EventId` value, log levels for the verbose message.
  - Lease-container naming/defaulting strategy on the Cosmos builder, provided it needs no *required* separate user configuration.
  - Internal refactors, helper types, and test organization within the touch set.
  - Dedicated ASB topic/subscription names in `service-bus-config.json` and whether `RequiresSession` is needed for assertions.
  - Whether `Messaging.AzureServiceBus` needs any change at all (expected: none).
  - Which side of the `PersonEaten` pair the integration test uses (write-model preferred per AC-7) and the associated test-csproj `ProjectReference`.
  - Exact serialisation-settings override surface on the builder (default must remain `ForMessageBus` for the bus payload and the registered `CosmosClient` serializer for reads).
- **Must escalate** (decision → target role):
  - Any required configuration value not suppliable via existing fluent Cosmos/ASB configuration → Tim Genge
  - Public API change beyond the surface approved in §3 → Tim Genge (T-2)
  - New external NuGet dependency → Tim Genge (T-3)
  - Scope/touch-set/AC changes, new package-graph edge not justified in the Continuity Pack, or test isolation requiring shared-fixture semantic changes → Tim Genge (T-4)
  - AC-7 cannot be satisfied without creating new event types or altering serialisation behaviour → Tim Genge (Consultation Request Pack; human direction at drafting)
  - Persisted/wire-format change to existing surfaces → Tim Genge (T-1)
  - Security-relevant change → Tim Genge (T-5)
- **Forbidden actions:** publishing packages, version bumps, force-push/history rewrite, committing secrets, modifying `EventDocument`/`EventEnvelope`/writer/reader/storage formats, reviving `CascadeEsdm.Infrastructure.Tests`, adding `IConfiguration` binding, running more than one listener instance.
- **Stop conditions:** any T-n trigger; change feed cannot satisfy redelivery semantics without a design change outside the envelope; tests cannot be made green after reasonable effort.
- **Consult triggers:** WR-cascade-dotnet T-1 through T-5 as listed above.
- **Acceptable risk thresholds:** brief risk tier `medium` — medium-tier triggers are blocking; low-risk reversible decisions may be made and recorded in the Continuity Pack.

## 8. Version management [extend]

Clarifications land as deltas linked to a Resolution Record. This file is the rolled-up canonical brief.

| Version | Date | Change | Resolution Record |
|---|---|---|---|
| 1 | 2026-12-09 | Initial | — |
| 2 | 2026-12-09 | Serialisation rules verified and pinned (Cosmos `$type` = write-model AQN; bus `$type` = EventExtractor schema name); designated existing test pair `OtherTestDomain`↔`OtherTestDomain.Schema` `PersonEaten`; consult trigger if new events/serialisation changes would be needed | Human direction during drafting |
| 3 | 2026-12-09 | Status `draft` → `approved` on human instruction "Please approve the MB" | — |
| — | 2026-12-09 | Status `approved` → `done`; merged via PR https://github.com/tsgenge/cascade/pull/42; post-implementation consults resolved as RR-0006 (generic feed), RR-0007 (agnostic docs), RR-0008 (publisher rename) | RR-0009 |
