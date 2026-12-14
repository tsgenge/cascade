---
id: MRP-MB-0006
title: Projection listener — Service Bus topic to view projectors
mission: MB-0006@1
runbook: WR-cascade-dotnet@3
mission_runbook: none
mentorship: MP-MB-0006@1
mentorship_packs:
  - MP-cascade-core@3
resolutions:
  - RR-MB-0006-01
readiness: code-complete
branch: devin/1797236375-projection-listener
reviewed_commit: a8978360746ca0be3cf4d4fce4a0a34aa3930a58
pr: https://github.com/tsgenge/cascade/pull/44
risk_tier: medium
created: 2026-12-14
review_outcome: pending
review_resolution: none
---

# MRP-MB-0006: Projection listener — Service Bus topic to view projectors

## Summary [core]

Code-complete pending repo-owner review. All 11 acceptance properties pass under MB-0006 as amended by active RR-MB-0006-01.
Adds an opt-in hosted projection listener that fans one published event topic out to per-view subscriptions and scoped `IViewProjector<TView>` instances, with outcome/exception-based settlement and a transport-neutral receiver factory implemented for Azure Service Bus.
Verification: 637 tests passed, 0 failed; new-component coverage is 100% line (370/370) and 98.81% branch (166/168); C-1/C-2/C-3/C-4 green. Devin Review findings are resolved or decided through RR-MB-0006-01.
Decision needed: repo-owner judgment of `accept`, `changes required`, or `reject` for this MRP.

## Review history [core]

| Reviewed commit | Reviewer | Date | Judgment | Resolution Record | Blocker or disposition |
|---|---|---|---|---|---|
| a8978360746ca0be3cf4d4fce4a0a34aa3930a58 | pending | pending | pending | none | awaiting repo-owner review |

## 1. Scope-to-proof map [core]

| Acceptance property | Check | Evidence | Status |
|---|---|---|---|
| AC-1: one `ProjectionListener` is registered as an `IHostedService`; duplicate registration throws a clear `InvalidOperationException` | Unit tests for registration count and duplicate builder invocation | `ProjectionListenerBuilderTests.Build_WhenValid_RegistersOneHostedService`; `Build_WhenCalledTwice_ThrowsInvalidOperationException`; `AddProjectionListener_WhenValid_ReturnsBuilderAndRegistersHostedService` | pass |
| AC-2: `.AddView<TView>()` registers individual views; re-adding a view throws before host startup | Unit tests for duplicate view and subscription validation | `ProjectionListenerBuilderTests.AddView_WhenViewAddedTwice_ThrowsInvalidOperationException`; `AddView_WhenSubscriptionAlreadyUsedIgnoringCase_ThrowsInvalidOperationException`; `AddView_WhenSubscriptionWhitespace_ThrowsArgumentException` | pass |
| AC-3: one required topic and at least one view; exactly one receiver per view on that topic with unique default/overridden subscriptions | Unit tests resolving the hosted service through a receiver-factory substitute | `Build_WhenTopicMissing_ThrowsInvalidOperationException`; `Build_WhenNoViews_ThrowsInvalidOperationException`; `Build_WhenResolved_CreatesOneReceiverPerViewOnSameTopicWithViewSubscriptions` verifies `CreateReceiver("events", nameof(ProjectionViewA))` and `CreateReceiver("events", "custom-b")` once each | pass |
| AC-4: hosted service starts/stops all receivers and stops already-started receivers when a later start fails | Unit tests with receiver substitutes | `ProjectionListenerTests.StartAsync_StartsEveryReceiver`; `StopAsync_StopsEveryReceiver`; `StartAsync_WhenLaterReceiverFails_StopsAlreadyStartedReceivers` | pass |
| AC-5: each message deserialises an `EventEnvelope` with bus defaults or supplied settings, resolves scoped `IViewProjector<TView>`, and invokes `ProjectAsync` | Unit tests for projector invocation, scoped lifetime, custom serialisation; integration test for default bus serialisation | `HandleMessage_InvokesMatchingProjectorWithDeserialisedEnvelope`; `HandleMessage_WhenProjectorIsScoped_CreatesANewScopePerMessage`; `HandleMessage_WhenCustomSerialisationSettingsSupplied_UsesThem`; integration test uses `DefaultSerialisationSettings.ForMessageBus()` end-to-end | pass |
| AC-6: Success/Stale/NotApplicable/RecordNotFound complete; Faulted/Replay dead-letter with outcome reason | Theory tests over all outcomes | `HandleMessage_WhenProjectionOutcomeDoesNotFault_CompletesMessage` for completing outcomes; `HandleMessage_WhenProjectionOutcomeCannotComplete_DeadLettersWithOutcomeReason` for `Faulted` and `Replay` | pass |
| AC-7: deserialisation, projector-resolution, and projector exceptions dead-letter with an exception chain suitable for `DeadLetterMessageFormatter` | Unit tests for each exception source | `HandleMessage_WhenProjectorThrows_DeadLettersWithThrownExceptionInReasonChain`; `HandleMessage_WhenProjectorResolutionFails_DeadLettersWithResolutionExceptionInReasonChain`; `HandleMessage_WhenBodyIsInvalidJson_DeadLettersMessage`; `HandleMessage_WhenEnvelopeDeserialisesNull_DeadLettersMessage` | pass |
| AC-8: an exception in one receiver pipeline does not prevent other view receivers from projecting the same topic message | Unit test with one throwing and one succeeding projector on independent receivers | `HandleMessage_WhenOneProjectorThrows_OtherReceiverPipelineStillProjects` | pass |
| AC-9: Testcontainers Azure Service Bus integration publishes one `EventEnvelope` and invokes every registered mocked projector with an equivalent envelope | Functional integration test against the emulator | `ProjectionListenerIntegrationTests.ProjectionListener_WhenEventEnvelopePublished_InvokesEveryRegisteredViewProjector` passed; one message to `projection-stream` reached both `ProjectionViewA` and `ProjectionViewB` session subscriptions | pass |
| AC-10: >95% unit coverage for new components or exact tooling limitation | Coverlet/`XPlat Code Coverage` run, cobertura parsed for new production files | New-component executable coverage: 100% line (370/370), 98.81% branch (166/168); `IMessageReceiverFactory` is interface-only and has no executable lines. No tooling limitation | pass |
| AC-11, as amended by RR-MB-0006-01: build/test green; no existing production implementations changed except the narrowly authorized `ViewBuilder.Views` initialization; no unapproved external dependencies; docs updated | C-1/C-2/C-3/C-4, diff inspection, docs diff | C-1 build 0 errors; C-2 637 passed/0 failed; C-3/C-4 green; the only modified existing production `.cs` file is `ViewBuilder.cs`, explicitly authorized by active RR-MB-0006-01 and covered by `ViewBuilderTests`; only already repo-used hosting/test packages referenced; `docs/ProjectionListener.md`, `docs/CompositionUsage.md`, root and package READMEs updated | pass |

## 2. Verification bundle [core]

| Check | Command | Result | Output |
|---|---|---|---|
| C-1 | `dotnet build Cascade.Esdm.slnx --configuration Release --no-restore` | 0 errors; warnings are pre-existing contract/write-model/test/package-tooling warnings, none in new files | terminal |
| C-2 | `dotnet test Cascade.Esdm.slnx --configuration Release --no-build` | 637 passed, 0 failed: Contracts 124, SharedKernel 13, ReadModel 119, EventExtractor 100, WriteModel 281 | terminal |
| C-3 | `./build-local.ps1 -SkipTests` using locally installed PowerShell 7.4.6 | Green; package-references pack path completed and `CascadeEsdm.Contracts` remains explicitly referenced only by `CascadeEsdm.SharedKernel.Abstractions` | terminal / ignored `artifacts/*.nupkg` |
| C-4 | `./build-local.ps1` using locally installed PowerShell 7.4.6 | Green; restore, package-mode tests and scripted pack completed successfully | terminal / ignored `artifacts/*.nupkg` |
| Coverage | `dotnet test tests/CascadeEsdm.ReadModel.Tests/CascadeEsdm.ReadModel.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage"` | 119 passed, 0 failed; new-component coverage 100% line (370/370), 98.81% branch (166/168) | terminal / generated cobertura parsed then removed |
| Azure Service Bus package spot-check | `dotnet pack src/infrastructure/CascadeEsdm.Messaging.AzureServiceBus/CascadeEsdm.Messaging.AzureServiceBus.csproj --configuration Release --output ./artifacts /p:Version=1.0.0-local /p:UseProjectReferences=false /p:CascadeVersion=1.0.0-local` | Green; nuspec includes the new description and dependencies on `CascadeEsdm.SharedKernel`, `CascadeEsdm.WriteModel.Abstractions`, and `Azure.Messaging.ServiceBus` | terminal / ignored `artifacts/CascadeEsdm.Messaging.AzureServiceBus.1.0.0-local.nupkg` |

- **New tests added:** 60 net new test cases in `CascadeEsdm.ReadModel.Tests` (read-model test count increased from 59 to 119), including the Testcontainers integration test.
- **Edge and failure cases covered:** duplicate listener/view/subscription; missing topic/views/factory/projector; open-generic projector registration; receiver factory validation and session/non-session construction; receiver start failure cleanup; all projection outcomes; invalid/null JSON; projector resolution/execution failures; scoped projector lifetime; custom serialisation; independent receiver pipelines; async-only scoped dependency disposal; first/repeated `ViewBuilder` registration; constructor guards.
- **Property-style checks:** outcome-to-settlement theory coverage across every `ProjectionOutcome`; per-view receiver creation verifies exact topic/subscription pairs and invocation counts.
- **Relevant logs:** Testcontainers Service Bus emulator started with dedicated `projection-stream` topic and session-enabled `ProjectionViewA`/`ProjectionViewB` subscriptions; the integration assertion completed in the normal test run.

## 3. Engineering hygiene evidence [core]

- **Lint / static analysis:** no compiler warnings are reported from new production or test files; remaining warnings match existing contract/write-model/test/package-tooling warning categories.
- **Complexity signals:** listener settlement is concentrated in one small hosted service; transport construction remains behind the receiver factory; builders mirror existing validation style.
- **Change coherence** (touch set matches scope): production additions are limited to `CascadeEsdm.ReadModel`, `CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Messaging`, and `CascadeEsdm.Messaging.AzureServiceBus`; tests are limited to `CascadeEsdm.ReadModel.Tests`; documentation/package metadata and ASE governance artifacts account for the remaining diff. The only existing production `.cs` modification is the one-line `ViewBuilder.Views` initialization explicitly authorized by RR-MB-0006-01.
- **Style adherence:** file-scoped namespaces, explicit constructors/guard clauses, neighboring builder naming, xUnit + FluentAssertions + NSubstitute, Testcontainers configuration consistent with existing functional tests.

## 4. Rationale and trade-offs [core]

- **What was done:** added `IMessageReceiverFactory`; added Azure Service Bus receiver-factory construction/bootstrap; added the hosted projection listener, per-view endpoint abstraction, builder and `ReadModelBuilder` extension; added unit/integration coverage and public documentation.
- **Why this approach:** a factory preserves transport neutrality while allowing the listener itself to enforce one topic and unique per-view subscriptions. Azure Service Bus construction stays in the infrastructure package. Scoped projector resolution matches read-model dependency lifetimes. `Replay` dead-letters because replay orchestration is explicitly out of scope.
- **Alternatives considered and why rejected:** requiring consumers to pre-register keyed receivers per view was rejected because the listener could not enforce the single-topic/unique-subscription invariant and bootstrapping would be repetitive; constructing Service Bus processors directly in `CascadeEsdm.ReadModel` was rejected because it would couple the read model to one transport and break package layering.
- **Divergence from conceptual plan:** none material. Exact API names, session opt-in, subscription derivation, internal helpers, and coverage command were inside the approved autonomy envelope.

## 5. Plan ledger [extend]

| Conceptual plan checkpoint | Executed | Divergence | Rationale / RR |
|---|---|---|---|
| 1. Abstractions, listener, receiver factory, and fluent bootstrap compile as additive code | yes | none | — |
| 2. Unit tests green for validation, receiver creation, dispatch, settlement, dead-letter propagation, serialisation override, scoped resolution, and start/stop fan-out | yes | none | additional resolution/custom-serialisation/scoped tests were routine coverage strengthening inside existing ACs |
| 3. Testcontainers integration test green across all registered per-view subscriptions/projectors | yes | none | — |
| 4. Coverage evidence confirms >95% line/branch coverage of new components | yes | none | 100% line, 98.81% branch |
| 5. WR-cascade-dotnet C-1/C-2 green; C-3/C-4 run because project files changed and risk is medium | yes | none | PowerShell was not preinstalled; PowerShell 7.4.6 was installed locally outside the repo to run the unmodified script |
| Authorized pre-existing `ViewBuilder.Views` initialization fix | yes | approved scope exception | RR-MB-0006-01; regression coverage in `ViewBuilderTests` |

## 6. Exploration archive [extend]

| Experiment / approach | Outcome | Key measurement | Pointer |
|---|---|---|---|
| Pre-registering one keyed receiver per view | rejected conceptually | cannot enforce single-topic/unique-subscription invariant centrally | MB-0006 §2 / CP-MB-0006 |
| Constructing Azure Service Bus processors in the read model | rejected conceptually | couples read model to one transport and breaks layering | MB-0006 §2 / CP-MB-0006 |
| Session-enabled Testcontainers subscriptions for both views | passed | one sessioned envelope reached both mocked projectors | `ProjectionListenerIntegrationTests` |
| `dotnet tool install --global PowerShell` | failed | package lacks `DotnetToolSettings.xml` | terminal; superseded by local tarball install |
| PowerShell 7.4.6 tarball under `~/.local/powershell` | passed | both `build-local.ps1` modes completed green | terminal |

## 7. Machine-readable manifest [extend]

```yaml
evidence:
  - id: E-1
    type: test-run
    pointer: terminal — dotnet test Cascade.Esdm.slnx --configuration Release --no-build (637 passed, 0 failed)
    access: internal
  - id: E-2
    type: test-run
    pointer: terminal — CascadeEsdm.ReadModel.Tests coverage run (119 passed; new components 370/370 lines, 166/168 branches)
    access: internal
  - id: E-3
    type: log
    pointer: terminal — build-local.ps1 -SkipTests and full build-local.ps1 green
    access: internal
  - id: E-4
    type: log
    pointer: terminal — Azure Service Bus package spot-check pack green
    access: internal
  - id: E-5
    type: test-run
    pointer: tests/CascadeEsdm.ReadModel.Tests/FunctionalTests/ProjectionListenerIntegrationTests.cs — Testcontainers integration source
    access: internal
```

## 8. Audit trail [extend]

- **Mission Brief:** MB-0006@1
- **Workflow Runbook:** WR-cascade-dotnet@3
- **Mission Runbook:** none
- **Mentorship Packs:** MP-MB-0006@1, derived from MP-cascade-core@3
- **Resolution Records:** RR-MB-0006-01 (active), authorizing only the minimal pre-existing `ViewBuilder.Views` initialization fix
- **Consultation Request Packs raised:** CRP-MB-0006-01 (resolved by RR-MB-0006-01), raised because fixing the pre-existing uninitialized `ViewBuilder.Views` list crossed the original no-existing-production-change boundary
- **Key tool outputs / logs / traces:** CP-MB-0006, local terminal evidence above, branch `devin/1797236375-projection-listener`

## 9. Risk and rollout plan [core]

- **Blast radius:** primarily additive public API: `IMessageReceiverFactory`, `UsingAzureServiceBusReceiverFactory`, `ServiceBusReceiverFactoryBuilder`, `AddProjectionListener`, and `ProjectionListenerBuilder`. Existing listener/publisher/projector implementations are untouched. The one authorized existing-component fix makes the previously failing first `WithViews` registration work as intended.
- **Backward compatibility:** projection listening is fully opt-in; consumers that do not call `AddProjectionListener` receive no additional hosted service. No persisted or wire format changed. The authorized `ViewBuilder` fix changes a startup failure into the intended registration behavior and adds no breaking API or behavioral requirement.
- **Rollout steps:** merge to `develop`; consumers create matching topic subscriptions and opt in through fluent configuration. Package publication remains governed by the existing release workflow.
- **Rollback plan:** revert the merge commit. Because the feature is opt-in, rollback does not alter consumers that never enabled it; consumers that did enable it must remove the listener configuration before or with the revert.
- **Open risks:** delivery remains at-least-once, so projectors must tolerate duplicates; subscriptions are not auto-created; `Replay` currently dead-letters by design until the planned decorator/replay mission. The AI-context package resource was not updated because that path was outside the approved touch set; canonical `docs/`, root README, composition docs, and package READMEs were updated.

## 10. Compliance, access, and retention notes [extend]

- **Access control / redaction:** no secrets added; only emulator connection strings supplied at runtime by Testcontainers.
- **Data-handling constraints:** dead-letter reasons use the existing exception-chain formatter; message payloads are not copied into new logging or exception text.
- **Retention expectations:** normal repository and CI artifact retention.

## 11. Integration readiness and timing [extend]

- **Dependencies:** no new external dependency beyond the approved direct `Microsoft.Extensions.Hosting.Abstractions` reference in `CascadeEsdm.ReadModel`; test projects use `Testcontainers.ServiceBus` and `Microsoft.Extensions.DependencyInjection`, both already used in the repository at the same versions.
- **Compatibility notes:** shared abstractions remain `netstandard2.1;net10.0`; `CascadeEsdm.ReadModel` remains `net10.0`-only; Azure Service Bus infrastructure remains on its existing target framework configuration.
- **Recommended sequencing:** land independently after owner acceptance. Follow-up decorator/replay work should be a separate mission.
- **Flags:** none.
