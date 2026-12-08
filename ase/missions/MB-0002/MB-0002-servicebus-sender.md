---
id: MB-0002
title: Service Bus sender — retrospective coverage and docs
version: 1
status: draft
owner: Tim Genge
approver: Tim Genge
approved:
risk_tier: medium       # medium: public API addition (already on branch) + new test coverage + docs
mentorship: ase/missions/MB-0002/mentorship/MP-MB-0002.md
mentorship_packs:
  - MP-cascade-core@2
runbook: WR-cascade-dotnet@2
mission_runbook: none
continuity_pack: ase/missions/MB-0002/continuity/CP-MB-0002.md
resolutions: []
created: 2026-12-08
---

# MB-0002: Service Bus sender — retrospective coverage and docs

## 1. Goal and intent [core]

- **Objective:** Bring the Azure Service Bus sender — already implemented on branch `servicebus-sender` (commit `e9f3ffb`: `IMessageSender`, `AzureServiceBusSender`, `ServiceBusSenderBuilder`, `UsingAzureServiceBusSender` overloads, `BusEntityMissingException`) — under ASE governance. Audit the implementation against the `IMessageSender` contract and receiver-side conventions, prove it with integration tests against the ASB emulator testcontainer, and update documentation for the new public API.
- **User value:** adopters get a transport-agnostic `IMessageSender` for publishing to Service Bus topics/queues; integration tests prove DI bootstrapping and real send/batch/missing-entity behavior; docs make the feature discoverable.
- **Non-goals:**
  - No changes to the receiver path (`AzureServiceBusReceiver*`, `ServiceBusReceiverBuilder`, `UsingAzureServiceBusReceiver`, `PolicyListener`).
  - No queue-specific features, sessions, dead-lettering, or settlement semantics.
  - No message wire-format changes (body bytes + `ApplicationProperties` passthrough stays as implemented; verify, do not redesign).
  - No new external NuGet dependencies (`Testcontainers.ServiceBus` is already referenced by `CascadeEsdm.WriteModel.Tests`).
  - No package publish, version bump, or release work.
  - No reviving of the stale, out-of-solution `tests/CascadeEsdm.Infrastructure.Tests/` directory.
- **Non-negotiable constraints:**
  - Integration tests live in `tests/CascadeEsdm.WriteModel.Tests/FunctionalTests` and reuse `SharedContainerFixture` / `service-bus-config.json` (WR-cascade-dotnet §3 testing expectations; human decision at drafting).
  - `netstandard2.1` compatibility preserved in shipped code (MP-cascade-core@2#R-3).
  - `UseProjectReferences`/`$(CascadeVersion)` dual-reference pattern holds for any touched csproj (MP-cascade-core@2#R-7).
  - Docs updated in the same change per MP-cascade-core@2#R-8.

## 2. Conceptual plan [core]

- **Strategy:** Review the five files added by `e9f3ffb` against the `IMessageReceiver`/`ServiceBusReceiverBuilder` conventions and the `IMessageSender` contract; fix in-scope defects found. Add a sender test environment (an `IntegrationEnvironment` registering `UsingAzureServiceBusSender`, unnamed and/or named) plus a functional test class exercising bootstrapping and real sends against the emulator. Verify sends by receiving on a subscription with `Azure.Messaging.ServiceBus` directly or via the existing receiver infrastructure. Update `README.md`, `docs/PolicyListener.md` (or the appropriate messaging doc), and `docs/CompositionUsage.md` for the sender API. Finish with the runbook check ladder.
- **Checkpoints:**
  1. Sender implementation audited; defects fixed or escalated; Continuity Pack records findings.
  2. Test environment compiles; sender resolves from DI (unnamed `IMessageSender` and named/keyed registration).
  3. `SendAsync` to a topic verified end-to-end (message received on a subscription with body and application properties intact); `SendBatchAsync` delivers all messages; missing entity surfaces `BusEntityMissingException`.
  4. Docs reflect the sender API; `dotnet build` + `dotnet test` green (C-1, C-2); C-3 if csproj/packaging touched; C-4 at S-4 (medium tier).
- **Slow-mode triggers / decision boundaries:**
  - Implementation defect requiring wire-format, signature, or behavior change beyond test coverage → stop, CRP (T-1/T-2/T-4).
  - Tests cannot pass against the emulator without changing shared container config in ways that affect existing functional tests → stop, CRP (T-4).
  - Choice of dedicated topic/subscription entities in `service-bus-config.json` → agent decides for isolation, records in Continuity Pack.

## 3. Success criteria [core]

- **In scope:** `src/infrastructure/CascadeEsdm.Messaging.AzureServiceBus/` sender files and `src/shared/CascadeEsdm.SharedKernel.Abstractions/` messaging/exception files as needed; `tests/CascadeEsdm.WriteModel.Tests/FunctionalTests/` (new environment + test class, `service-bus-config.json` additions if needed); `README.md`, `docs/PolicyListener.md`, `docs/CompositionUsage.md`, `src/tools/CascadeEsdm.AIContext/ai-context/cascade-esdm.md` as needed for R-8.
- **Out of scope:** receiver changes, new packages/projects, queue coverage, publish/versioning, the stale `CascadeEsdm.Infrastructure.Tests` directory.
- **Acceptance properties:**
  - AC-1: Sender implementation reviewed; any defect fixed stays within the approved public surface (`IMessageSender`, `UsingAzureServiceBusSender` overloads, `BusEntityMissingException`) and is recorded in the Continuity Pack.
  - AC-2: A functional test environment registers the sender via `UsingAzureServiceBusSender` against `SharedContainerFixture.ServiceBusConnectionString`; tests resolve `IMessageSender` (default registration) and the named/keyed registration.
  - AC-3: `SendAsync` to an emulator topic is verified by receiving the message on a subscription — body bytes and `ApplicationProperties` round-trip intact.
  - AC-4: `SendBatchAsync` delivers a multi-message batch to the emulator and all messages are receivable.
  - AC-5: Sending to a non-existent queue/topic throws `BusEntityMissingException` (both `SendAsync` and `SendBatchAsync` paths covered).
  - AC-6: Sender test entities in `service-bus-config.json` (if added) are dedicated to the sender tests so they cannot interfere with policy-listener functional tests.
  - AC-7: Docs updated per R-8: `README.md` package description no longer says "receiver" only; `docs/PolicyListener.md` (or a messaging doc) documents `IMessageSender`, `UsingAzureServiceBusSender`, named senders, and `BusEntityMissingException`; `docs/CompositionUsage.md` builder listing includes the sender overloads; AI context doc updated if it enumerates the messaging API.
- **Preconditions:** branch `servicebus-sender` checked out; Docker available for testcontainers; baseline `dotnet build`/`dotnet test` green.
- **Postconditions:** sender is covered by integration tests and documented; no receiver behavior changed.
- **Budgets:** none specified.

## 4. Curated context [core]

- **Key files / modules:**
  - Implementation: `src/infrastructure/CascadeEsdm.Messaging.AzureServiceBus/{AzureServiceBusSender.cs,ServiceBusSenderBuilder.cs,InfrastructureBuilderExtensions.cs,ServiceBusReceiverBuilder.cs,AzureServiceBusReceiverBase.cs}`; `src/shared/CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Messaging/IMessageSender.cs`; `src/shared/CascadeEsdm.SharedKernel.Abstractions/Exceptions/BusEntityMissingException.cs`
  - Test infra: `tests/CascadeEsdm.WriteModel.Tests/FunctionalTests/Environment/{SharedContainerFixture.cs,IntegrationEnvironment.cs,IntegrationCollection.cs,WriteContext.cs,service-bus-config.json}`; existing ASB usage example `tests/CascadeEsdm.WriteModel.Tests/FunctionalTests/PolicyListeningTests.cs`; unit-test analog `tests/CascadeEsdm.WriteModel.Tests/UnitTests/Composition/ServiceBusReceiverBuilderTests.cs`
  - Docs: `README.md` (package table ~line 49), `docs/PolicyListener.md`, `docs/CompositionUsage.md`, `src/tools/CascadeEsdm.AIContext/ai-context/cascade-esdm.md`
- **Architectural boundaries:** `CascadeEsdm.Messaging.AzureServiceBus` is an optional infrastructure provider; `IMessageSender` lives in SharedKernel.Abstractions alongside `IMessageReceiver`; tests consume the package via project reference already present in `CascadeEsdm.WriteModel.Tests.csproj`.
- **Known gotchas:**
  - `ServiceBusSenderBuilder.Build()` registers `IMessageSender` unkeyed only when `_name == nameof(ServiceBusSenderBuilder)`; named registrations are keyed — mirror receiver builder semantics when testing.
  - All functional tests share one `Integration` collection and one set of containers — run sequentially, but messages persist in the emulator across test classes; use dedicated sender entities to avoid cross-test interference.
  - The emulator config (`service-bus-config.json`) currently defines only topics `example-stream`, `second-stream`, `partitioned-stream` with subscriptions consumed by policy-listener environments.
  - `AzureServiceBusSender.SendAsync`/`SendBatchAsync` create and dispose a sender per call (`await using`); batch loop throws `InvalidOperationException` if a single message exceeds batch size.
- **Mentorship Packs in scope:** `ase/missions/MB-0002/mentorship/MP-MB-0002.md` (sources: MP-cascade-core@2)
- **Domains / change classes:** messaging, integration-testing, documentation; test-coverage, public-api-docs
- **Mentorship rules relied on:** MP-cascade-core@2#R-1, R-3, R-5, R-6, R-7, R-8 (invariants); R-2, R-4, R-9 reviewed — not directly binding (no contract/serialization/package-graph changes expected; R-9 noted in case a csproj is touched)
- **Workflow Runbook entry point:** WR-cascade-dotnet@2
- **Examples to follow:** `ServiceBusReceiverBuilderTests` (DI registration assertions); `PolicyListeningTests` (emulator send/verify pattern); `WriteContext`/`IntegrationEnvironment` (environment shape).
- **Data model notes:** `IMessageSender.SendAsync(queueOrTopic, Message, ct)` / `SendBatchAsync(queueOrTopic, IEnumerable<Message>, ct)`; `Message` carries `Body` (string) and `ApplicationProperties` (`Dictionary<string,object>`); `BusEntityMissingException` maps `ServiceBusFailureReason.MessagingEntityNotFound` with `EntityPath`.
- **Resuming from:** n/a

## 5. Implementation guidance [extend]

- **Preferred patterns:** mirror `ServiceBusReceiverBuilder`/`UsingAzureServiceBusReceiver` structure for any sender fixes; follow `IntegrationEnvironment` subclass pattern for the sender test environment; xUnit + FluentAssertions per neighboring tests.
- **Areas to avoid:** do not modify receiver classes, `PolicyListener`, or shared fixture lifecycle; do not add queues to the emulator config unless a test genuinely needs one (topic coverage was chosen at drafting); do not weaken assertions to pass.
- **Do-not-touch APIs:** `IMessageReceiver`, receiver builders, `IPolicyDispatcher`, storage/querying interfaces.
- **Compatibility constraints:** shipped sender surface is as committed; changes to public signatures require T-2 escalation.
- **Security constraints:** connection string comes only from `SharedContainerFixture`; no secrets in code or config.

## 6. Validation plan and evidence obligation [core]

| Acceptance property | Check method | Required evidence |
|---|---|---|
| AC-1 | Code review of `e9f3ffb` diff vs contract; Continuity Pack notes | Review notes; list of fixes (if any) |
| AC-2 | Functional test resolving `IMessageSender` default + named/keyed | Test names/results |
| AC-3 | Integration test: send → receive on subscription, assert body + properties | Test name/result; emulator round-trip |
| AC-4 | Integration test: batch send → receive all | Test name/result |
| AC-5 | Integration test: missing entity → `BusEntityMissingException` (both methods) | Test names/results |
| AC-6 | Diff of `service-bus-config.json`; confirm dedicated entities | Config diff; isolation rationale in Continuity Pack |
| AC-7 | Docs diff review; grep for stale "receiver"-only descriptions | Doc diffs; grep output |

- **Required checks / test tiers:** WR-cascade-dotnet C-1 (build) and C-2 (tests) at S-3 — functional tests require Docker; C-3 if any csproj/packaging file changes; C-4 (`./build-local.ps1`) at S-4 per medium risk tier.

## 7. Autonomy envelope [core]

- **Allowed decisions:**
  - Test environment class name/shape and test class organization within `FunctionalTests/`.
  - Whether verification receiving uses `Azure.Messaging.ServiceBus` directly or the existing receiver infrastructure.
  - Dedicated topic/subscription names added to `service-bus-config.json`.
  - Internal refactors of sender implementation that preserve the approved public surface.
  - Exact doc placement/wording within the listed files.
- **Must escalate** (decision → target role):
  - Persisted/wire format or message-shape change → Tim Genge (T-1)
  - Public API change beyond the committed sender surface → Tim Genge (T-2)
  - New external NuGet dependency → Tim Genge (T-3)
  - Scope/touch-set/AC changes, or test isolation requiring changes to shared fixture semantics → Tim Genge (T-4)
  - Security-relevant change → Tim Genge (T-5)
- **Forbidden actions:** publishing packages, version bumps, force-push/history rewrite, modifying receiver behavior, committing secrets, reviving `CascadeEsdm.Infrastructure.Tests`.
- **Stop conditions:** any T-n trigger; emulator cannot support required scenario without infra changes outside the envelope; tests cannot be made green after reasonable effort.
- **Consult triggers:** WR-cascade-dotnet T-1 through T-5 as listed above.
- **Acceptable risk thresholds:** brief risk tier `medium` — medium-tier triggers are blocking; low-risk reversible decisions may be made and recorded in the Continuity Pack.

## 8. Version management [extend]

Clarifications land as deltas linked to a Resolution Record. This file is the rolled-up canonical brief.

| Version | Date | Change | Resolution Record |
|---|---|---|---|
| 1 | 2026-12-08 | Initial (retrospective — sender code already on branch) | — |
