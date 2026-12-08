---
id: MB-0002
title: Service Bus sender — retrospective coverage and docs
version: 2
status: active
owner: Tim Genge
approver: Tim Genge
approved: 2026-12-08
risk_tier: medium       # medium: public API addition to SharedKernel.Abstractions + new test coverage
mentorship: ase/missions/MB-0002/mentorship/MP-MB-0002.md
mentorship_packs:
  - MP-cascade-core@2
runbook: WR-cascade-dotnet@2
mission_runbook: none
continuity_pack: ase/missions/MB-0002/continuity/CP-MB-0002.md
resolutions: []
created: 2026-12-08
---

# MB-0002: Service Bus sender — retrospective coverage and session support

## 1. Goal and intent [core]

- **Objective:** Bring the Azure Service Bus sender — implemented on branch `servicebus-sender` (commit `e9f3ffb`: `IMessageSender`, `AzureServiceBusSender`, `ServiceBusSenderBuilder`, `UsingAzureServiceBusSender` overloads, `BusEntityMissingException`) — under ASE governance, and extend it with optional session support. Concretely: harden the `Message` record, introduce a `SessionId` value object and a `MessageOptions` record (with nullable `SessionId`, designed for future extension) beside `IMessageSender`, apply `ServiceBusMessage.SessionId` on send when options supply one (including per-message sessions for batches via an injected resolver), prove everything with integration tests against the ASB emulator testcontainer.
- **User value:** adopters get a transport-agnostic `IMessageSender` that supports session-aware sends; the `Message` API is null-safe and ergonomic; integration tests prove DI bootstrapping and real send/batch/session/missing-entity behavior against the emulator.
- **Non-goals:**
  - No documentation updates — deferred deliberately: `IMessageSender` is not yet used by public interfaces, so R-8 doc updates are consciously descoped for this mission (human direction at drafting; revisit when the sender is exposed publicly).
  - No changes to receiver behavior — receivers keep constructing `Message` without session options (populating session info from `ServiceBusReceivedMessage.SessionId` is out of scope).
  - No queue-specific features, dead-lettering, or settlement semantics.
  - No message wire-format changes beyond setting `ServiceBusMessage.SessionId` when `MessageOptions.SessionId` is supplied; body bytes + `ApplicationProperties` passthrough stays as implemented.
  - No new external NuGet dependencies (`Testcontainers.ServiceBus` and `Azure.Messaging.ServiceBus` are already available to the test project).
  - No package publish, version bump, or release work.
  - No reviving of the stale, out-of-solution `tests/CascadeEsdm.Infrastructure.Tests/` directory.
- **Non-negotiable constraints:**
  - Integration tests live in `tests/CascadeEsdm.WriteModel.Tests/FunctionalTests` and reuse `SharedContainerFixture` / `service-bus-config.json` (human decision at drafting).
  - Integration tests verify sends by listening with `Azure.Messaging.ServiceBus` components (`ServiceBusReceiver` / `ServiceBusSessionReceiver`) directly — they must NOT depend on `IMessageReceiver` or other ESDM infrastructure implementations (human direction at drafting; candidate mentorship-pack update proposed separately).
  - `netstandard2.1` compatibility preserved in shipped code (MP-cascade-core@2#R-3).
  - `UseProjectReferences`/`$(CascadeVersion)` dual-reference pattern holds for any touched csproj (MP-cascade-core@2#R-7).
  - Public API additions stay within the surface approved in this brief (T-2 boundary).

## 2. Conceptual plan [core]

- **Strategy:** Reshape the messaging contract in `SharedKernel.Abstractions`: harden `Message` as an immutable record (null-safe construction), add a `SessionId` value object (`IValueObject<string>` from Contracts) and a `MessageOptions` record exposing nullable `SessionId` plus a convenient blank default (e.g. static `Empty`/`Default` member), all beside `IMessageSender`. Extend `IMessageSender` so `SendAsync` takes optional `MessageOptions` and `SendBatchAsync` takes a per-message session resolver (`Func<Message, SessionId?>` or `Func<Message, MessageOptions?>` — agent's choice, recorded). Update `AzureServiceBusSender`/`ServiceBusSenderBuilder` and the internal `AzureServiceBusMessage`/`AzureServiceBusSessionMessage` subclasses to match. Add a sender test environment plus functional tests that bootstrap the sender via DI and verify against the emulator using raw ASB receivers — including a session-enabled subscription for session assertions. Finish with the runbook check ladder.
- **Checkpoints:**
  1. Contract reshaped (`Message` hardened, `SessionId` VO, `MessageOptions`, `IMessageSender` signatures) and all call sites compile; sender sets `ServiceBusMessage.SessionId` when `MessageOptions.SessionId` is present.
  2. Test environment compiles; sender resolves from DI (default `IMessageSender` and named/keyed registration).
  3. `SendAsync` verified end-to-end via a raw ASB receiver (body + `ApplicationProperties` intact); session send verified on a session-enabled subscription (`SessionId` asserted); `SendBatchAsync` delivers all messages including per-message sessions via the resolver; missing entity surfaces `BusEntityMissingException` on both paths.
  4. `dotnet build` + `dotnet test` green (C-1, C-2); C-3 if csproj/packaging touched; C-4 at S-4 (medium tier).
- **Slow-mode triggers / decision boundaries:**
  - Any need to change receiver behavior or the `Message` shape consumed by `IMessageReceiver` handlers beyond additive optional members → stop, CRP (T-1/T-4).
  - Tests cannot pass against the emulator without changing shared container semantics affecting existing functional tests → stop, CRP (T-4).
  - Exact public API shape (parameter order, option defaults, resolver signature, static factory names) → agent decides within the constraints in §3/§5, records in Continuity Pack.
  - Session-enabled entity requirements in `service-bus-config.json` (e.g. `RequiresSession` subscription) → agent decides, dedicated entities only (AC-6).

## 3. Success criteria [core]

- **In scope:** `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Messaging/` (`Message.cs`, `IMessageSender.cs`, new `SessionId`/`MessageOptions` types); `src/infrastructure/CascadeEsdm.Messaging.AzureServiceBus/` sender + message-mapping files (minimal receiver-subclass constructor adjustments only); `tests/CascadeEsdm.WriteModel.Tests/` unit + functional tests and `service-bus-config.json`.
- **Out of scope:** receiver behavior changes, docs, new packages/projects, queue coverage, publish/versioning, `CascadeEsdm.Infrastructure.Tests`.
- **Acceptance properties:**
  - AC-1: `Message` is an immutable record that rejects null `Body`/`ApplicationProperties` at construction; existing `new Message(body, properties)` call sites still compile or are updated.
  - AC-2: A `SessionId` value object (`IValueObject<string>`) and a `MessageOptions` record with a nullable `SessionId` property and a convenient blank/default value (e.g. static `Empty`/`Default` member) exist beside `IMessageSender` in `CascadeEsdm.SharedKernel.Infrastructure.Messaging`.
  - AC-3: `IMessageSender.SendAsync` accepts optional `MessageOptions`; when `MessageOptions.SessionId` is present the emitted `ServiceBusMessage.SessionId` is set — verified by receiving on a session-enabled subscription and asserting `SessionId`.
  - AC-4: `IMessageSender.SendBatchAsync` accepts a per-message session resolver (method-injected `Func`-style parameter, e.g. `Func<Message, SessionId?>` or `Func<Message, MessageOptions?>`) so each message can carry its own session; mixed session/no-session batches behave correctly.
  - AC-5: A functional test environment registers the sender via `UsingAzureServiceBusSender` against `SharedContainerFixture.ServiceBusConnectionString`; tests resolve `IMessageSender` (default) and the named/keyed registration.
  - AC-6: `SendAsync` round-trip verified using `Azure.Messaging.ServiceBus` receivers directly (no `IMessageReceiver` dependency): body bytes and `ApplicationProperties` intact.
  - AC-7: `SendBatchAsync` delivers a multi-message batch; all messages receivable via raw ASB receiver.
  - AC-8: Sending to a non-existent queue/topic throws `BusEntityMissingException` on both `SendAsync` and `SendBatchAsync`.
  - AC-9: Emulator entities used by sender tests (including any `RequiresSession` subscription needed for AC-3/AC-4) are dedicated to these tests in `service-bus-config.json` and cannot interfere with policy-listener functional tests.
  - AC-10: Unit tests cover `Message`/`MessageOptions`/`SessionId` construction rules (null rejection, defaults) alongside existing composition tests.
- **Preconditions:** branch `servicebus-sender` checked out; Docker available for testcontainers; baseline `dotnet build`/`dotnet test` green.
- **Postconditions:** sender supports optional sessions, is hardened, and is covered by integration tests that verify via the ASB SDK directly; no receiver behavior changed; no docs changed.
- **Budgets:** none specified.

## 4. Curated context [core]

- **Key files / modules:**
  - Contract: `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Messaging/{Message.cs,IMessageSender.cs,IMessageReceiver.cs,MessageAction.cs,IMessageExceptionHandler.cs}`; `IValueObject<T>` in `src/contracts/CascadeEsdm.Contracts/ValueObjects/IValueObject.cs` (Contracts is referenced by SharedKernel.Abstractions per MP-cascade-core@2#R-9)
  - Implementation: `src/infrastructure/CascadeEsdm.Messaging.AzureServiceBus/{AzureServiceBusSender.cs,ServiceBusSenderBuilder.cs,InfrastructureBuilderExtensions.cs,AzureServiceBusMessage.cs,AzureServiceBusReceiver.cs,AzureServiceBusSessionReceiver.cs}`
  - Test infra: `tests/CascadeEsdm.WriteModel.Tests/FunctionalTests/Environment/{SharedContainerFixture.cs,IntegrationEnvironment.cs,IntegrationCollection.cs,service-bus-config.json}`; examples `PolicyListeningTests.cs`, `UnitTests/Composition/ServiceBusReceiverBuilderTests.cs`, `UnitTests/Policies/*Message*Tests.cs`
- **Architectural boundaries:** `IMessageSender`/`Message`/`SessionId`/`MessageOptions` live in SharedKernel.Abstractions (shared by sender and receiver); `AzureServiceBusSender` is the only implementation; tests consume the messaging package via existing project reference.
- **Known gotchas:**
  - `Message` is subclassed by internal records `AzureServiceBusMessage`/`AzureServiceBusSessionMessage` (receiver path) — constructor changes must keep them compiling; receiver call sites pass `(body, applicationProperties)` today.
  - `ServiceBusSenderBuilder.Build()` registers `IMessageSender` unkeyed only when `_name == nameof(ServiceBusSenderBuilder)`; named registrations are keyed — mirror receiver builder semantics in tests.
  - All functional tests share one `Integration` collection and one container set — sequential, but messages persist in the emulator across classes; dedicated sender entities required (AC-9).
  - `service-bus-config.json` currently defines only topics `example-stream`, `second-stream`, `partitioned-stream` with subscriptions consumed by policy-listener environments; session verification needs a `RequiresSession: true` entity (topic subscription or queue — agent's choice, dedicated).
  - ASB session sends require `ServiceBusMessage.SessionId`; receiving sessions requires `ServiceBusSessionReceiver` (plain `ServiceBusReceiver` cannot accept session messages on a session-enabled entity).
  - `AzureServiceBusSender` creates/disposes a `ServiceBusSender` per call; batch loop throws `InvalidOperationException` if a single message exceeds batch size.
- **Mentorship Packs in scope:** `ase/missions/MB-0002/mentorship/MP-MB-0002.md` (sources: MP-cascade-core@2)
- **Domains / change classes:** messaging, integration-testing; public-api-addition, test-coverage
- **Mentorship rules relied on:** MP-cascade-core@2#R-1, R-3, R-5, R-6, R-7, R-9 (invariants); R-8 consciously descoped per human direction (no docs this mission — see §1 non-goals); R-2, R-4 not binding (no domain contracts or serialization components touched)
- **Workflow Runbook entry point:** WR-cascade-dotnet@2
- **Examples to follow:** `ServiceBusReceiverBuilderTests` (DI assertions); `PolicyListeningTests` (emulator usage pattern — but verify with raw ASB receivers per §1); `IValueObject<T>` implementations in Contracts for `SessionId` shape.
- **Data model notes:** `IMessageSender.SendAsync(queueOrTopic, Message, ct)` / `SendBatchAsync(queueOrTopic, IEnumerable<Message>, ct)` today; `Message` has `Body` (string) + `ApplicationProperties` (`IReadOnlyDictionary<string,object>`); new `MessageOptions` carries nullable `SessionId` (`IValueObject<string>`); `BusEntityMissingException` maps `ServiceBusFailureReason.MessagingEntityNotFound` with `EntityPath`.
- **Resuming from:** n/a

## 5. Implementation guidance [extend]

- **Preferred patterns:** value objects as immutable `record`s implementing `IValueObject<T>` (see `Subject`, `Tenant`); options types as records with a static default/empty member; guard clauses (`ArgumentNullException`) in constructors per repo error-handling style; mirror `ServiceBusReceiverBuilder` conventions.
- **Areas to avoid:** do not modify receiver classes beyond minimal constructor-call adjustments; do not add queues unless a test genuinely needs one; do not weaken assertions; do not couple tests to `IMessageReceiver`.
- **Do-not-touch APIs:** `IMessageReceiver`, `IMessageExceptionHandler`, `MessageAction`, receiver builders, `IPolicyDispatcher`, storage/querying interfaces.
- **Compatibility constraints:** `Message`'s existing `(string, IReadOnlyDictionary<string,object>)` construction should remain source-compatible where reasonable (optional parameters/defaults); `IMessageSender` signature changes are approved by this brief — anything beyond is T-2.
- **Security constraints:** connection string comes only from `SharedContainerFixture`; no secrets in code or config.

## 6. Validation plan and evidence obligation [core]

| Acceptance property | Check method | Required evidence |
|---|---|---|
| AC-1 | Unit tests for null/invalid construction; compile all `new Message(` call sites | Test names/results; grep showing call sites |
| AC-2 | Inspect new types; confirm location/shape/defaults | File list; API surface notes in Continuity Pack |
| AC-3 | Integration test: session send → `ServiceBusSessionReceiver` asserts `SessionId` | Test name/result |
| AC-4 | Integration test: batch with resolver → per-message `SessionId` asserted | Test name/result |
| AC-5 | DI resolution tests (default + named/keyed) | Test names/results |
| AC-6 | Integration test: send → raw `ServiceBusReceiver` receive, assert body + properties | Test name/result |
| AC-7 | Integration test: batch receive-all | Test name/result |
| AC-8 | Integration test: missing entity → `BusEntityMissingException` (both methods) | Test names/results |
| AC-9 | Diff of `service-bus-config.json`; confirm dedicated + `RequiresSession` entities | Config diff; isolation rationale in Continuity Pack |
| AC-10 | Unit test project results for new construction tests | Test names/results |

- **Required checks / test tiers:** WR-cascade-dotnet C-1 (build) and C-2 (tests) at S-3 — functional tests require Docker; C-3 if any csproj/packaging file changes; C-4 (`./build-local.ps1`) at S-4 per medium risk tier. No docs-evidence row: docs descoped per §1.

## 7. Autonomy envelope [core]

- **Allowed decisions:**
  - Exact API shape within the approved surface: `SessionId`/`MessageOptions` member names, static default member (`Empty`/`Default`), optional-parameter placement, batch resolver signature (`Func<Message, SessionId?>`, `Func<Message, MessageOptions?>`, or equivalent).
  - Test environment class name/shape and test class organization within `FunctionalTests/`.
  - Dedicated topic/subscription (and session-enabled entity) names in `service-bus-config.json`.
  - Minimal receiver-subclass constructor adjustments needed by the `Message` reshape.
  - Internal refactors preserving the approved public surface.
- **Must escalate** (decision → target role):
  - Persisted/wire format or message-shape change beyond `SessionId` → Tim Genge (T-1)
  - Public API change beyond the surface approved in §3 → Tim Genge (T-2)
  - New external NuGet dependency → Tim Genge (T-3)
  - Scope/touch-set/AC changes, or test isolation requiring changes to shared fixture semantics → Tim Genge (T-4)
  - Security-relevant change → Tim Genge (T-5)
- **Forbidden actions:** publishing packages, version bumps, force-push/history rewrite, modifying receiver behavior, coupling tests to `IMessageReceiver`, committing secrets, reviving `CascadeEsdm.Infrastructure.Tests`, updating docs (descoped — see §1).
- **Stop conditions:** any T-n trigger; emulator cannot support required scenario without infra changes outside the envelope; tests cannot be made green after reasonable effort.
- **Consult triggers:** WR-cascade-dotnet T-1 through T-5 as listed above.
- **Acceptable risk thresholds:** brief risk tier `medium` — medium-tier triggers are blocking; low-risk reversible decisions may be made and recorded in the Continuity Pack.

## 8. Version management [extend]

Clarifications land as deltas linked to a Resolution Record. This file is the rolled-up canonical brief.

| Version | Date | Change | Resolution Record |
|---|---|---|---|
| 1 | 2026-12-08 | Initial (retrospective — sender code already on branch) | — |
| 2 | 2026-12-08 | Status `approved` → `active` on human instruction "Start execution of MB-0002" | — |
