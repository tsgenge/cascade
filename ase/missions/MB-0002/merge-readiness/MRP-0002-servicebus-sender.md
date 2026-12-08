---
id: MRP-0002
title: Service Bus sender — retrospective coverage and session support
mission: MB-0002@2
runbook: WR-cascade-dotnet@2
mission_runbook: none
mentorship: MP-MB-0002@1
mentorship_packs:
  - MP-cascade-core@2
resolutions: []
readiness: code-complete
pr: pending
risk_tier: medium
created: 2026-12-08
review_outcome: pending
---

# MRP-0002: Service Bus sender — retrospective coverage and session support

## Summary [core]

Code-complete pending human review (merge-ready requires pack approval). All 10 acceptance properties pass: contract reshaped (`Message` hardened, `SessionId` VO, `MessageOptions`), `IMessageSender` gained optional `MessageOptions` + per-message batch resolver, `AzureServiceBusSender` applies `ServiceBusMessage.SessionId`, and 8 new functional tests verify send/batch/session/missing-entity against the ASB emulator via raw `Azure.Messaging.ServiceBus` receivers. 559 tests green, 0 failures; `build-local.ps1` green. No open risks; no decisions needed beyond review acceptance. PR not yet raised — no `gh`/GitHub MCP in this environment; branch pushed, compare URL provided to human.

## 1. Scope-to-proof map [core]

| Acceptance property | Check | Evidence | Status |
|---|---|---|---|
| AC-1 | Unit tests + compile all `new Message(` call sites | `UnitTests/Messaging/MessageTests.cs` (3 tests: null body, null props, valid); 3 existing call sites compile unchanged; receiver subclasses unmodified | pass |
| AC-2 | Inspect new types | `SessionId.cs` (`record : IValueObject<string>`, rejects null/whitespace), `MessageOptions.cs` (nullable `SessionId`, `static Empty`), both in `SharedKernel.Infrastructure.Messaging` beside `IMessageSender` | pass |
| AC-3 | Integration test session send → `ServiceBusSessionReceiver` asserts `SessionId` | `ServiceBusSenderTests.SendAsync_With_SessionId_Sets_SessionId_On_Received_Message` — pass | pass |
| AC-4 | Integration test batch with resolver → per-message `SessionId` | `SendBatchAsync_With_SessionResolver_Sets_SessionId_Per_Message` (2 sessions × 2 msgs) + `SendBatchAsync_With_Mixed_Session_And_NonSession_Messages_Delivers_All` — pass | pass |
| AC-5 | DI resolution tests (default + named/keyed) | `ServiceBusSenderTests.Sender_Resolves_From_Service_Provider` (default `IMessageSender` + keyed `"secondary"`) + `ServiceBusSenderBuilderTests` (3 tests) — pass | pass |
| AC-6 | Integration test send → raw `ServiceBusReceiver`, body + properties | `SendAsync_Message_Can_Be_Received_With_Body_And_ApplicationProperties` — pass | pass |
| AC-7 | Integration test batch receive-all | `SendBatchAsync_Delivers_All_Messages` (3 msgs) — pass | pass |
| AC-8 | Missing entity → `BusEntityMissingException` both methods | `SendAsync_To_Missing_Entity_Throws_BusEntityMissingException`, `SendBatchAsync_To_Missing_Entity_Throws_BusEntityMissingException` — pass | pass |
| AC-9 | `service-bus-config.json` diff; dedicated + `RequiresSession` entities | Added `sender-stream`/`sender-policies` (RequiresSession false) and `sender-session-stream`/`sender-session` (RequiresSession true); existing 3 topics untouched — isolation rationale in CP-MB-0002 | pass |
| AC-10 | Unit tests for construction rules | `MessageTests`, `SessionIdTests`, `MessageOptionsTests` (11 cases) — pass | pass |

## 2. Verification bundle [core]

| Check | Command | Result | Output |
|---|---|---|---|
| C-1 | `dotnet build --configuration Release` | 0 errors (both TFMs; pre-existing warnings only) | terminal |
| C-2 | `dotnet test --configuration Release --no-build` | 559 passed, 0 failed (SharedKernel 13, ReadModel 59, Contracts 124, EventExtractor 100, WriteModel 263 incl. Docker functional) | terminal |
| C-3 | `./build-local.ps1 -SkipTests` | not run — no csproj/packaging files changed (runbook condition not met) | — |
| C-4 | `./build-local.ps1` | Green — restore, build, tests, pack in Package References (CI) mode; 9 packages created | terminal / `artifacts/*.nupkg` |

- **New tests added:** 8 functional (`ServiceBusSenderTests`) + 11 unit cases (`UnitTests/Messaging/*`, `UnitTests/Composition/ServiceBusSenderBuilderTests`) = 21 test cases total (incl. theory rows).
- **Edge and failure cases covered:** null `Body`/`ApplicationProperties` rejection; null/whitespace `SessionId`; missing-connection-string builder guard; missing entity on both send paths; mixed session/no-session batch; per-message sessions across two session IDs.
- **Property-style checks:** none beyond suite conventions.
- **Relevant logs:** functional tests ran against Testcontainers ASB emulator (`azure-messaging/servicebus-emulator`) sharing `SharedContainerFixture`; session tests used `ServiceBusClient.AcceptSessionAsync` + `ServiceBusSessionReceiver` with retry for session-creation timing.

## 3. Engineering hygiene evidence [core]

- **Lint / static analysis:** compiler warnings only; no new warnings introduced by this change (verified in build output — warning set matches baseline).
- **Complexity signals:** `AzureServiceBusSender` batch loop unchanged except per-message options resolution; no receiver behavior touched.
- **Change coherence:** touch set = `SharedKernel.Abstractions/Infrastructure/Messaging` (4 files), `Messaging.AzureServiceBus/AzureServiceBusSender.cs` (1 file), `tests/CascadeEsdm.WriteModel.Tests` (env + config + 5 test files). No csproj changes.
- **Style adherence:** file-scoped namespaces, explicit record constructors, guard-clause style matching `AzureServiceBusSender`/`Subject`; FluentAssertions + xUnit per MP-cascade-core@2#R-5.

## 4. Rationale and trade-offs [core]

- **What was done:** reshaped messaging contract per brief; implemented session-aware send; added emulator entities and raw-SDK verification tests.
- **Why this approach:** `MessageOptions`-returning batch resolver (`Func<Message, MessageOptions?>`) chosen over `Func<Message, SessionId?>` for future per-message option extension; two dedicated topics (plain + session) chosen over one topic/two subscriptions so sessionless messages never fan out to a `RequiresSession` subscription; `AcceptSessionAsync` used because SDK 7.18.2 lacks receiver-level session accept.
- **Alternatives considered and why rejected:** `init` accessor on `MessageOptions` (rejected — `IsExternalInit` unavailable on netstandard2.1; explicit ctor per repo record convention); single topic with session + non-session subscriptions (rejected — sessionless sends could be rejected/dead-lettered on the session subscription); upgrading `Azure.Messaging.ServiceBus` for receiver-level `AcceptSessionAsync` (rejected — unnecessary dependency change, T-3).

## 5. Plan ledger [extend]

| Conceptual plan checkpoint | Executed | Divergence | Rationale / RR |
|---|---|---|---|
| 1. Contract reshaped, call sites compile, `SessionId` applied on send | Yes | none | — |
| 2. Test environment compiles; sender resolves default + named/keyed | Yes | none | — |
| 3. `SendAsync`/`SendBatchAsync`/session/missing-entity verified via raw ASB receivers | Yes | none | — |
| 4. `dotnet build` + `dotnet test` green; C-4 at S-4 | Yes | C-3 skipped | No csproj/packaging changes — runbook condition not met |

## 6. Exploration archive [extend]

| Experiment / approach | Outcome | Key measurement | Pointer |
|---|---|---|---|
| `init` on `MessageOptions.SessionId` | Failed — CS0518 on netstandard2.1 | build error | CP-MB-0002 dead ends |
| `TestContext.Current.CancellationToken` | Failed — xUnit 2.x lacks `TestContext` | compile error | CP-MB-0002 dead ends |
| Session entities as topic subscriptions with `RequiresSession` | Works — emulator honors flag; `AcceptSessionAsync` receives session messages | session tests pass | `service-bus-config.json` |

## 7. Machine-readable manifest [extend]

```yaml
evidence:
  - id: E-1
    type: test-run
    pointer: terminal — `dotnet test --configuration Release --no-build` (559 passed, 0 failed)
    access: internal
  - id: E-2
    type: test-run
    pointer: terminal — filtered run listing all 21 new test names passed
    access: internal
  - id: E-3
    type: log
    pointer: terminal — `./build-local.ps1` full pipeline green, 9 nupkgs in artifacts/
    access: internal
```

## 8. Audit trail [extend]

- **Mission Brief:** MB-0002@2
- **Workflow Runbook:** WR-cascade-dotnet@2
- **Mission Runbook:** none
- **Mentorship Packs:** MP-MB-0002@1, derived from MP-cascade-core@2
- **Resolution Records:** none
- **Consultation Request Packs raised:** none (no T-n triggers fired; all API additions within §3/AC-approved surface)
- **Key tool outputs / logs / traces:** CP-MB-0002 decision table; commits `87ca130` (activation), implementation commit on `servicebus-sender`

## 9. Risk and rollout plan [core]

- **Blast radius:** `IMessageSender` signature change is source-compatible (new params optional) but binary-breaking at IL level; safe because the sender API exists only on this unmerged branch — no released package exposes it. `Message` ctor unchanged; receiver path untouched.
- **Backward compatibility:** `new Message(body, props)` call sites unchanged; `SendAsync(t, m, ct)` / `SendBatchAsync(t, msgs, ct)` call sites compile unchanged.
- **Rollout steps:** merge PR → packages publish via `publish-packages.yml` on release.
- **Rollback plan:** revert merge commit; no persisted/wire-format migration (only additive `SessionId` on `ServiceBusMessage` when options supplied).
- **Open risks:** none identified. `SessionId` length/charset not validated against ASB 128-char limit — SDK surfaces broker errors; acceptable for current scope.

## 10. Compliance, access, and retention notes [extend]

- **Access control / redaction:** emulator connection string from `SharedContainerFixture` only; no secrets in code or config.
- **Data-handling constraints:** n/a — test messages only.
- **Retention expectations:** standard repo artifacts/CI retention.

## 11. Integration readiness and timing [extend]

- **Dependencies:** none new (`Azure.Messaging.ServiceBus` 7.18.2 and `Testcontainers.ServiceBus` already referenced).
- **Compatibility notes:** `netstandard2.1` + `net10.0` both build clean; `UseProjectReferences`/`$(CascadeVersion)` dual-reference pattern untouched (no csproj changes).
- **Recommended sequencing:** land before any public exposure of `IMessageSender`; docs update (descoped R-8) should accompany first public consumer.
- **Flags:** none.
