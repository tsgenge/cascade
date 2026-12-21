---
id: MB-0006
title: Projection listener — Service Bus topic to view projectors
version: 5
status: active
owner: Tim Genge
approver: Tim Genge
approved: 2026-12-14
risk_tier: medium
mentorship: ase/missions/MB-0006/mentorship/MP-MB-0006.md
mentorship_packs:
  - MP-cascade-core@4
runbook: WR-cascade-dotnet@3
mission_runbook: none
continuity_pack: ase/missions/MB-0006/continuity/CP-MB-0006.md
resolutions:
  - RR-MB-0006-01
  - RR-MB-0006-02
  - RR-MB-0006-03
  - RR-MB-0006-04
  - RR-MB-0006-05
  - RR-MB-0006-06
created: 2026-12-14
---

# MB-0006: Projection listener — Service Bus topic to view projectors

## 1. Goal and intent [core]

- **Objective:** Add a read-side `ProjectionListener` hosted service that hosts one message receiver per registered view. Every receiver listens to the single configured topic emitted to by the event stream publisher, using a unique subscription derived from or explicitly assigned to that view. Each received `EventEnvelope` is projected through the scoped `IViewProjector<TView>` for the receiver's view. Projector exceptions dead-letter the message with a useful dead-letter reason based on the thrown exception.
- **User value:** adopters can opt in to read-side projection from the published event stream without writing hosted-service, receiver fan-out, subscription, or message-settlement plumbing for each view.
- **Non-goals:**
  - No replay orchestration, distributed locking policy changes, projection logging redesign, or new decorator work in this mission.
  - No changes to existing production component implementations, public behavior, persisted formats, wire formats, event contracts, `IViewProjector<TView>`, `ProjectionResult<TView>`, `IMessageReceiver`, `IMessageSender`, `EventStreamPublisher`, or `PolicyListener`, except the bounded read-model composition, configuration-validation, infrastructure-owned view-container, and view-partition-key changes explicitly authorized by RR-MB-0006-01, RR-MB-0006-02, RR-MB-0006-03, RR-MB-0006-04, RR-MB-0006-05, and RR-MB-0006-06.
  - No `IConfiguration`/appsettings binding; configuration remains fluent.
  - No new projects/packages and no package publish, version bump, or release work.
  - No exactly-once semantics; transport delivery remains at-least-once.
- **Non-negotiable constraints:**
  - The implementation is primarily additive. “No existing components should be changed” means existing production types and behavior must not be modified except the bounded changes explicitly authorized by active RR-MB-0006-01, RR-MB-0006-02, RR-MB-0006-03, RR-MB-0006-04, RR-MB-0006-05, and RR-MB-0006-06; necessary project-file, test-configuration, documentation, and registration changes are allowed.
  - Only one projection-listener hosted service may be registered for an endpoint/application; duplicate `AddProjectionListener` calls throw a validation exception consistent with existing builder validation.
  - Within one listener, each view may be added at most once. Re-adding the same view throws an `InvalidOperationException` with guidance consistent with existing build validation.
  - Every view added through composition must have exactly one concrete, same-assembly `ViewProfileConfiguration<TView>`; zero/multiple violations across all configured views are collated into one `AggregateException` during composition validation as required by RR-MB-0006-04.
  - View-container selection is infrastructure-owned: exactly one `IViewContainerDefinition` implementation must be registered, normally through Cosmos `WithViewContainer<TContainer>()`, and read-model composition must not accept container arguments as required by RR-MB-0006-05.
  - Physical view-storage partition keys are view-qualified as required by RR-MB-0006-06: after `[PartitionFormat]` token substitution, `-` plus the invariant-lowercase simple view type name is always appended. No conditional string matching is used, no migration/backfill/dual-read path is required because no existing production or test data needs transformation, and duplicate simple-view-name validation is not added in this mission.
  - Every view receiver uses the same configured topic and a unique subscription. Subscription names default to a deterministic view-based name and may be overridden per view if the fluent API admits an override.
  - The listener resolves `IViewProjector<TView>` in a dependency-injection scope per message so scoped projector dependencies behave like the existing read-model components.
  - Message bodies use the same bus serialisation defaults as other consumers: `DefaultSerialisationSettings.ForMessageBus()` unless explicitly overridden through the listener builder.
  - `netstandard2.1` compatibility is preserved in abstraction/shared assemblies; `CascadeEsdm.ReadModel` remains `net10.0`-only.

## 2. Conceptual plan [core]

- **Strategy:** Implement the projection-listener feature through additive read-model types: a `ProjectionListener` `IHostedService`, a `ProjectionListenerBuilder` with `.WithTopic(...)` and `.AddView<TView>()`-style registration, and a `ReadModelBuilder` extension. Transport neutrality is preserved by introducing a small additive receiver-factory abstraction in shared messaging abstractions; the Azure Service Bus package supplies an additive factory/bootstrap implementation that can create one receiver per topic/subscription pair, including session-enabled receivers where configured. The hosted service starts and stops all created receivers. For each message it deserialises the envelope, resolves that receiver's `IViewProjector<TView>` in a new scope, projects, and settles the message. Projector exceptions and faulting projection outcomes dead-letter with the exception passed through the existing receiver settlement pipeline so `DeadLetterMessageFormatter` records the exception tree. Non-faulting outcomes complete the message; replay outcomes are not enhanced in this mission and follow the explicit outcome mapping approved below. Candidate approaches considered: (1) receiver factory selected; (2) require consumers to pre-register one keyed receiver per view — rejected because the listener cannot enforce the single-topic/unique-subscription invariant and bootstrapping is repetitive; (3) put Azure Service Bus construction directly in `CascadeEsdm.ReadModel` — rejected because it couples the read-model package to one transport.
- **Composition decision:** active RR-MB-0006-02 replaces the legacy `WithViews`/`ViewBuilder` read-model composition path with `WithReadModel` → `UsingProjection` → `AddView`. Active RR-MB-0006-03 requires every added view's concrete `ViewProfileConfiguration<TView>` to be discoverable in the view's own assembly; active RR-MB-0006-04 tightens that rule to exactly one configuration per view and requires all zero/multiple violations to be collated into one aggregate bootstrapping failure. Active RR-MB-0006-05 moves view-container selection into infrastructure composition through exactly one registered `IViewContainerDefinition` implementation, normally configured by Cosmos `WithViewContainer<TContainer>()`, and removes container arguments from read-model composition. Active RR-MB-0006-06 qualifies every physical view-storage partition key with the invariant-lowercase simple view type name so different view types cannot overwrite one another in the shared view container. The projection listener remains the additive hosted-service feature; the composition replacement, profile-configuration correction, infrastructure-owned view-container correction, and partition-key qualification are bounded approved exceptions to the original additive-only constraint.
- **Checkpoints:**
  1. Abstractions, listener, receiver factory, and fluent bootstrap compile with no production behavior changes outside active RR-MB-0006-01/RR-MB-0006-02/RR-MB-0006-03/RR-MB-0006-04/RR-MB-0006-05/RR-MB-0006-06 scope.
  2. Unit tests green for builder validation, duplicate-view and duplicate-listener rejection, per-view receiver creation, projector dispatch, outcome-to-settlement mapping, dead-letter exception propagation, serialisation override, scoped resolution, start/stop fan-out, configuration-cardinality collation, and view-container registration validation.
  3. Integration test green: an `EventEnvelope` sent to the Testcontainers ASB topic is received through all registered per-view subscriptions and invokes every registered mocked `IViewProjector<TView>`.
  4. Coverage evidence confirms >95% line/branch coverage of new components where measurable with the repository tooling.
  5. WR-cascade-dotnet C-1 and C-2 green; C-3/C-4 run if csproj/packaging changes or medium-risk delivery requires them.
- **Slow-mode triggers / decision boundaries:**
  - If `IHostedService` cannot be referenced by `CascadeEsdm.ReadModel` without adding `Microsoft.Extensions.Hosting.Abstractions`, the direct dependency on the already repo-used hosting abstractions package is treated as part of this approved surface. Any other new external NuGet dependency escalates under T-3.
  - Exact public names/signatures for the receiver factory, listener builder methods, subscription derivation, and Azure Service Bus factory bootstrap are agent-decidable within §3/§5 and must be recorded in the Continuity Pack.
  - If enforcing one topic/unique subscriptions cannot be done transport-neutrally without weakening layering or changing existing components, stop and raise a CRP rather than modifying existing production components.
  - If coverage tooling cannot produce usable per-file metrics locally, report that limitation rather than adding tooling dependencies without approval.

## 3. Success criteria [core]

- **In scope:** additive production files in `src/read/CascadeEsdm.ReadModel/`, `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Messaging/`, and `src/infrastructure/CascadeEsdm.Messaging.AzureServiceBus/`; the bounded legacy read-model composition replacement and profile-configuration correction authorized by RR-MB-0006-02/RR-MB-0006-03/RR-MB-0006-04; the bounded shared-storage marker, Cosmos view-container bootstrap, and read-store/composition correction authorized by RR-MB-0006-05; the bounded view-partition qualification correction authorized by RR-MB-0006-06; project files only where needed for compilation/test references; unit and functional tests under `tests/CascadeEsdm.ReadModel.Tests/` and `tests/CascadeEsdm.Infrastructure.Tests/`; additive Testcontainers Service Bus topic/subscription test configuration; additive/updated documentation and AI-context examples required by MP-cascade-core R-8 and RR-MB-0006-02/RR-MB-0006-04/RR-MB-0006-05/RR-MB-0006-06.
- **Out of scope:** items under §1 non-goals; changes to existing production component logic outside active Resolution Records; replay, locking, notification, telemetry decorator redesign; new package projects; publish/versioning.
- **Acceptance properties:**
  - AC-1: A `ReadModelBuilder` fluent extension registers exactly one `ProjectionListener` as an `IHostedService`; calling it more than once in one service collection throws an `InvalidOperationException` whose message clearly states that only one projection listener is allowed.
  - AC-2: The projection listener builder exposes `.AddView<TView>()` (or the closest approved equivalent) for individual view registration. Registering the same view type twice throws an `InvalidOperationException` before host startup.
  - AC-3: The builder requires one topic and at least one view. Every registered view causes exactly one receiver to be created for that same topic with a unique subscription derived from the view unless explicitly overridden; duplicate subscription names throw validation errors.
  - AC-4: The hosted service starts all created receivers and stops them all, including stopping already-started receivers if a later receiver fails to start where practical.
  - AC-5: For each received message, the listener deserialises an `EventEnvelope` using `DefaultSerialisationSettings.ForMessageBus()` by default or builder-supplied serialisation settings, resolves the scoped `IViewProjector<TView>` matching that receiver's view, and invokes `ProjectAsync` with the deserialised envelope.
  - AC-6: Successful, stale, not-applicable, and record-not-found projection outcomes complete the message. `Faulted` and `Replay` outcomes dead-letter the message because neither can be correctly projected by this mission's listener; the reason identifies the projection outcome when no exception exists.
  - AC-7: Any exception thrown by deserialisation, projector resolution, or `IViewProjector<TView>.ProjectAsync` dead-letters the message; the exception passed through settlement is suitable for `DeadLetterMessageFormatter` to include the thrown exception type/message chain in the dead-letter reason. Unit tests assert the propagation contract.
  - AC-8: Exceptions in one receiver pipeline do not prevent the other view receivers from receiving and projecting the same topic message.
  - AC-9: Integration coverage uses Testcontainers Azure Service Bus: publishing one `EventEnvelope` to the configured test topic causes all registered view subscriptions to receive it and every registered mocked `IViewProjector<TView>` to be invoked with an equivalent envelope.
  - AC-10: Unit coverage is >95% for new components when measured with available repository/CLI coverage tooling; any inability to measure is explicitly reported with the exact tooling limitation.
  - AC-11: `dotnet build` and `dotnet test` are green; no existing production component implementations are changed beyond the bounded exceptions authorized by active RR-MB-0006-01, RR-MB-0006-02, RR-MB-0006-03, RR-MB-0006-04, RR-MB-0006-05, and RR-MB-0006-06; no unapproved external dependencies are introduced; docs are updated for the new public API.
  - AC-12: Composition validation enforces exactly one concrete same-assembly `ViewProfileConfiguration<TView>` per configured view; zero/multiple violations are collated deterministically across all configured views and surfaced as one `AggregateException` during bootstrapping.
  - AC-13: Cosmos infrastructure exposes `WithViewContainer<TContainer>()`, registers exactly one discoverable `IViewContainerDefinition` implementation, and containerless projection composition uses that registered type for each view projection store; zero/multiple registrations fail during bootstrapping.
  - AC-14: Physical view-storage partition keys are formed by resolving the authored `[PartitionFormat]` tokens and then unconditionally appending `-` plus the invariant-lowercase simple view type name. Two view types using the same authored partition and logical row ID therefore write distinct Cosmos items; projection save/query/delete paths use the qualified partition. No migration/backfill/dual-read path is required because no existing data needs transformation.
- **Preconditions:** feature branch from `develop`; Docker available for Testcontainers; baseline restore/build/test available.
- **Postconditions:** consumers can fluently configure one projection-listener endpoint that fans a single published event topic out to per-view subscriptions and projectors, with dead-lettering of failed projections and no alteration to existing production behavior beyond the active resolution-approved composition replacement, configuration-cardinality validation, infrastructure-owned view-container composition, and view-qualified physical partition keys.
- **Budgets:** none specified.

## 4. Curated context [core]

- **Touch set:**
  - Files / modules: `src/read/CascadeEsdm.ReadModel/**`, `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Messaging/**`, `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Storage/**`, `src/infrastructure/CascadeEsdm.Messaging.AzureServiceBus/**`, `src/infrastructure/CascadeEsdm.Storage.CosmosDb/**`, `src/tools/CascadeEsdm.AIContext/ai-context/**`, `tests/CascadeEsdm.ReadModel.Tests/**`, `tests/CascadeEsdm.Infrastructure.Tests/**`, `docs/**`, `README.md`, project/test configuration files required by those paths
  - Domains: read-model, projection, messaging, infrastructure, integration-testing
  - Change classes: hosted-service, public-api-change, test-coverage, docs
- **Key files / modules:**
  - Read model composition and projectors: `src/read/CascadeEsdm.ReadModel/Composition/ReadModelBuilderExtensions.cs`, legacy `src/read/CascadeEsdm.ReadModel/Composition/ViewBuilder.cs` (to be removed under RR-MB-0006-02), planned `ProjectionBuilder` replacement, `src/read/CascadeEsdm.ReadModel.Abstractions/Projecting/{IViewProjector.cs,ProjectionResult.cs}`
  - Listener precedent: `src/write/CascadeEsdm.WriteModel/Policies/PolicyListener.cs`, `src/write/CascadeEsdm.WriteModel/Composition/PolicyListenerBuilder.cs`, `src/write/CascadeEsdm.WriteModel/Composition/WriteModelBuilderExtensions.cs`
  - Messaging abstractions/settlement: `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Messaging/{IMessageReceiver.cs,Message.cs,MessageAction.cs}`, `src/shared/CascadeEsdm.SharedKernel/Infrastructure/Messaging/DeadLetterMessageFormatter.cs`
  - Storage/container composition: `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Storage/{IDocumentContainerDefinition.cs,IEventStreamContainer.cs,IPartitionedContainer.cs}`, `src/infrastructure/CascadeEsdm.Storage.CosmosDb/{CosmosStorageBuilder.cs,InfrastructureBuilderExtensions.cs}`, `src/read/CascadeEsdm.ReadModel/Projecting/ViewProjectionStore.cs`
  - Azure Service Bus receiver precedent: `src/infrastructure/CascadeEsdm.Messaging.AzureServiceBus/{ServiceBusReceiverBuilder.cs,AzureServiceBusReceiver.cs,AzureServiceBusSessionReceiver.cs,InfrastructureBuilderExtensions.cs}`
  - Event publication counterpart: `src/write/CascadeEsdm.WriteModel/EventStream/EventStreamPublisher.cs`, `docs/EventStreamPublisher.md`
  - Tests: `tests/CascadeEsdm.WriteModel.Tests/UnitTests/Policies/PolicyListenerTests.cs`, `tests/CascadeEsdm.WriteModel.Tests/UnitTests/Composition/PolicyListenerBuilderTests.cs`, `tests/CascadeEsdm.WriteModel.Tests/FunctionalTests/PolicyListeningTests.cs`, `tests/CascadeEsdm.WriteModel.Tests/FunctionalTests/EventStreamPublisherTests.cs`, `tests/CascadeEsdm.WriteModel.Tests/FunctionalTests/Environment/service-bus-config.json`
- **Architectural boundaries:** read-side projection lives in `CascadeEsdm.ReadModel`; transport-neutral messaging abstractions live in shared kernel abstractions; Azure Service Bus construction stays in `CascadeEsdm.Messaging.AzureServiceBus`; no read-model dependency on Azure Service Bus; no infrastructure dependency on read-model assemblies.
- **Known gotchas:**
  - `CascadeEsdm.ReadModel` currently targets only `net10.0`; shared abstractions multi-target and must remain netstandard-compatible.
  - `IViewProjector<TView>.ProjectAsync` has no cancellation-token parameter.
  - `ProjectionResult<TView>.ToMessage()` already states that `Faulted` should be dead-lettered; `Replay` is not implemented by the current decorator set.
  - `IMessageReceiver.ApplyActionAsync` already accepts an exception and the Azure Service Bus receiver passes `DeadLetterMessageFormatter.GetDeadLetterReason(ex)` as the dead-letter reason.
  - Existing `UsingAzureServiceBusReceiver` creates exactly one processor for a fixed topic/subscription and does not expose a multi-receiver factory; reusing it per view would not let the projection listener enforce its invariants.
  - Event-stream publisher messages normally carry `SessionId = envelope.Subject.Value`; subscriptions in functional tests may require session-capable receivers.
  - Testcontainers Service Bus entities are static in `service-bus-config.json`; new projection-test subscriptions must be dedicated to this test topic.
- **Mentorship Packs in scope:** `ase/missions/MB-0006/mentorship/MP-MB-0006.md` (sources: MP-cascade-core@4)
- **Mentorship rules relied on:** MP-cascade-core@4#R-1, R-3, R-4, R-5, R-7, R-8, R-9, R-10; R-2 where new immutable public data types are introduced.
- **Workflow Runbook entry point:** WR-cascade-dotnet@3; mission runbook `none`.
- **Examples to follow:** `PolicyListener`/`PolicyListenerBuilder` for hosted service, scoped resolution, and validation guidance; `EventStreamPublisherBuilder` for single-host validation patterns; `ServiceBusReceiverBuilder` for Azure Service Bus receiver construction and session options; `PolicyListeningTests` and `EventStreamPublisherTests` for Testcontainers Service Bus usage.
- **Data model notes:** bus bodies are serialised `EventEnvelope` payloads whose `$type` names use the schema encoding produced by `DefaultSerialisationSettings.ForMessageBus()`.
- **Resuming from:** n/a

## 5. Implementation guidance [extend]

- **Preferred patterns:** additive files and extension classes rather than editing existing production extension classes, except the bounded `UsingProjection` composition replacement and profile-configuration correction authorized by RR-MB-0006-02/RR-MB-0006-03/RR-MB-0006-04, the bounded infrastructure-owned view-container correction authorized by RR-MB-0006-05, and the bounded partition-location correction authorized by RR-MB-0006-06; guard clauses and `InvalidOperationException` guidance matching neighboring builders; immutable value/record shapes for new public options where practical; constructor null validation; xUnit + FluentAssertions with NSubstitute or Moq consistent with neighboring tests.
- **Areas to avoid:** do not modify existing production component implementations outside active RR-MB-0006-01, RR-MB-0006-02, RR-MB-0006-03, RR-MB-0006-04, RR-MB-0006-05, and RR-MB-0006-06; do not implement replay, distributed-locking, notification, or telemetry behavior inside the listener; do not add configuration-file binding; do not create transport-specific types in the read-model package; do not create shared mutable statics.
- **Do-not-touch APIs:** existing implementations behind `IMessageReceiver`, `IMessageSender`, `IViewProjector<TView>`, `ProjectionResult<TView>`, `PolicyListener`, `EventStreamPublisher`, existing receiver/sender builders, storage/event-stream types except the bounded view-container marker/registration/store-constraint changes approved by RR-MB-0006-05 and the bounded physical partition-key derivation change approved by RR-MB-0006-06.
- **Compatibility constraints:** existing consumer bootstrapping must continue unchanged except the intentional removal/replacement of the legacy `WithViews`/`ViewBuilder` composition API approved by RR-MB-0006-02, the intentional fail-fast same-assembly view-profile configuration requirement approved by RR-MB-0006-03 and tightened to exactly-one aggregate validation by RR-MB-0006-04, the intentional infrastructure-owned view-container registration/composition change approved by RR-MB-0006-05, and the intentional view-qualified physical partition-key change approved by RR-MB-0006-06; the projection listener is opt-in. RR-MB-0006-06 accepts a direct persisted partition-key break with no migration/backfill/dual-read path because no existing production or test data needs transformation.
- **Security constraints:** no secrets in source or tests beyond existing emulator/test connection-string patterns; exception/dead-letter content follows existing dead-letter formatting behavior and must not introduce new sensitive payload copying.

## 6. Validation plan and evidence obligation [core]

| Acceptance property | Check method | Required evidence |
|---|---|---|
| AC-1 | Unit tests for single hosted-service registration and duplicate-call error | Test names/results |
| AC-2 | Unit tests for duplicate view registration | Test names/results |
| AC-3 | Unit tests for topic/view validation, per-view receiver creation, subscription uniqueness/defaulting/overrides | Test names/results |
| AC-4 | Unit tests with receiver factory/receiver fakes for start/stop fan-out and failure behavior | Test names/results |
| AC-5 | Unit tests with mocked `IViewProjector<TView>` and serialized envelopes | Test names/results |
| AC-6 | Unit tests mapping every `ProjectionOutcome` to settlement action/reason | Test names/results |
| AC-7 | Unit tests throwing from projector/deserialisation/resolution and asserting dead-letter exception propagation | Test names/results |
| AC-8 | Unit or integration test with one throwing projector and one succeeding projector | Test names/results |
| AC-9 | Testcontainers ASB integration test publishing one `EventEnvelope` and observing all mocked projectors | Test name/result |
| AC-10 | `dotnet test --collect:"XPlat Code Coverage"` or equivalent; parse generated coverage for new files | Coverage percentages/file names or tooling limitation |
| AC-11 | WR-cascade-dotnet C-1/C-2; C-3/C-4 as required; `git diff --name-only` review of production changes; docs diff | Check output; diff summary |
| AC-12 | Unit tests for zero, multiple, mixed missing/duplicate configuration violations, deterministic ordering, `AggregateException` shape, and successful single-configuration composition | Test names/results |
| AC-13 | Unit tests for Cosmos `WithViewContainer`, marker registration, containerless composition, zero/multiple marker registration failures, use of the registered implementation type, assembly scanning, and event-stream/view-container distinction | Test names/results |
| AC-14 | Unit tests for unconditional invariant-lowercase view-type suffixing, static/explicit/tenant/user token substitution before suffixing, same-base-partition cross-view isolation, and suffixing even when the authored format already contains the view name; existing store tests proving save/query/delete consume locator partitions | Test names/results |

- **Required checks / test tiers:** WR-cascade-dotnet C-1 and C-2 at S-3; C-3 if csproj/packaging files change; C-4 at S-4 because the brief is medium risk.

## 7. Autonomy envelope [core]

- **Allowed decisions:**
  - Exact public API names/signatures within the approved surface: listener class/builder/extension names, projection builder/extension names implementing RR-MB-0006-02, `.AddView<TView>()` overload shapes, subscription default derivation and optional override shape, receiver-factory abstraction and Azure factory bootstrap names, outcome-reason exception wrapper shape, test entity names.
  - Whether the receiver factory is keyed or unnamed, provided only one listener host is supported in this mission.
  - Whether session support is enabled by default or explicit on the Azure receiver factory, provided event-publisher topic consumption works in the integration test and the choice is documented.
  - Internal helper types, test doubles, test project organization, and dedicated Testcontainers entity names.
  - Exact coverage-measurement command using already available SDK/test-collector tooling.
- **Must escalate** (decision → target role):
  - Any change to an existing production component implementation or public behavior beyond additive registration/project-file necessities and the active RR-MB-0006-01/RR-MB-0006-02/RR-MB-0006-03/RR-MB-0006-04/RR-MB-0006-05/RR-MB-0006-06 scope → Tim Genge
  - Public API change beyond the surface approved in §3 → Tim Genge (T-2)
  - New external NuGet dependency other than direct use of the already repo-used `Microsoft.Extensions.Hosting.Abstractions` in `CascadeEsdm.ReadModel` → Tim Genge (T-3)
  - Persisted/wire-format change, including event serialisation or dead-letter format changes → Tim Genge (T-1)
  - Scope/touch-set/AC changes, inability to preserve transport-neutral layering, or inability to enforce one-topic/unique-subscription invariants → Tim Genge (T-4)
  - Security-relevant change → Tim Genge (T-5)
- **Forbidden actions:** modifying existing production component implementations outside active Resolution Records, publishing packages, version bumps, force-push/history rewrite, committing secrets, adding `IConfiguration` binding, creating additional hosted-service instances per endpoint, reviving stale test projects, implementing the deferred decorator work inside this listener.
- **Stop conditions:** any T-n trigger; integration cannot pass because the mandated architecture is impossible without forbidden changes; tests cannot be made green after reasonable effort; coverage tooling ambiguity prevents determining whether AC-10 is satisfied.
- **Consult triggers:** WR-cascade-dotnet T-1 through T-5 as listed above.
- **Acceptable risk thresholds:** brief risk tier `medium`; reversible naming/internal implementation decisions may be made and recorded in the Continuity Pack.

## 8. Version management [core]

| Version | Date | Change | Resolution Record |
|---|---|---|---|
| 1 | 2026-12-14 | Initial | — |
| 1 | 2026-12-14 | Status `draft` → `approved` on explicit approval "Approve MB-0006 and execute it now" | — |
| 1 | 2026-12-14 | Status `approved` → `active`; execution started under the same instruction | — |
| 2 | 2026-12-14 | Incorporated bounded legacy composition exceptions: RR-MB-0006-01 `ViewBuilder` initialization and RR-MB-0006-02 replacement of `WithViews`/`ViewBuilder` with `UsingProjection`; AI-context touch set added | RR-MB-0006-01, RR-MB-0006-02 |
| 3 | 2026-12-14 | Incorporated RR-MB-0006-03 profile-configuration resolution correction: same-assembly configuration discovery is mandatory and missing configurations fail bootstrapping with a collated exception | RR-MB-0006-03 |
| 4 | 2026-12-21 | Incorporated RR-MB-0006-04 exactly-one collated aggregate profile-configuration validation and RR-MB-0006-05 infrastructure-owned Cosmos view-container composition; shared-storage/Cosmos/infrastructure-test touch set added | RR-MB-0006-04, RR-MB-0006-05 |
| 5 | 2026-12-21 | Incorporated RR-MB-0006-06 view-qualified physical partition keys, direct no-migration posture, and regression coverage requirements | RR-MB-0006-06 |
