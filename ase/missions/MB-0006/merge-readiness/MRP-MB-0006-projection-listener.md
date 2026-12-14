---
id: MRP-MB-0006
title: Projection listener — Service Bus topic to view projectors
mission: MB-0006@2
runbook: WR-cascade-dotnet@3
mission_runbook: none
mentorship: MP-MB-0006@2
mentorship_packs:
  - MP-cascade-core@3
resolutions:
  - RR-MB-0006-01
  - RR-MB-0006-02
readiness: code-complete
branch: devin/1797236375-projection-listener
reviewed_commit: 202c3db69f4c3346bd521c93c6871c10a4eaa88e
pr: https://github.com/tsgenge/cascade/pull/44
risk_tier: medium
created: 2026-12-14
review_outcome: pending
review_resolution: none
---

# MRP-MB-0006: Projection listener — Service Bus topic to view projectors

## Summary [core]

Code-complete pending repo-owner review. All 11 acceptance properties pass under MB-0006@2 as amended by active RR-MB-0006-01 and RR-MB-0006-02.
Adds an opt-in hosted projection listener that fans one published event topic out to per-view subscriptions and scoped `IViewProjector<TView>` instances, with outcome/exception-based settlement and a transport-neutral receiver factory implemented for Azure Service Bus. As separately approved, replaces the obsolete nonfunctional `WithViews`/`ViewBuilder` composition path with `UsingProjection` and closed per-view decorated projector registration.
Verification: 647 tests passed, 0 failed; ReadModel coverage run passed 129/129; new-component coverage is 100% line (229/229 deduplicated file/lines) and 99.09% branch (109/110); C-1/C-2/C-3/C-4 green. PR CI and Devin Review are green on the reviewed implementation commit; the two latest review findings were fixed in `202c3db`.
Decision needed: repo-owner judgment of `accept`, `changes required`, or `reject` for this MRP.

## Review history [core]

| Reviewed commit | Reviewer | Date | Judgment | Resolution Record | Blocker or disposition |
|---|---|---|---|---|---|
| 202c3db69f4c3346bd521c93c6871c10a4eaa88e | pending | pending | pending | none | awaiting repo-owner review |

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
| AC-10: >95% unit coverage for new components or exact tooling limitation | Coverlet/`XPlat Code Coverage` run, cobertura parsed for new/replacement production files and deduplicated by file/line | New-component executable coverage: 100% line (229/229), 99.09% branch (109/110); `IMessageReceiverFactory` is interface-only and has no executable lines. No tooling limitation | pass |
| AC-11, as amended by RR-MB-0006-01 and RR-MB-0006-02: build/test green; no existing production implementations changed except the bounded legacy composition replacement; no unapproved external dependencies; docs updated | C-1/C-2/C-3/C-4, diff inspection, live-reference search, docs diff | C-1 build 0 errors; C-2 647 passed/0 failed; C-3/C-4 green; legacy `ViewBuilder`/`WithViews` is removed and replaced by `ProjectionBuilder`/`UsingProjection`; bounded existing-file changes are limited to `ReadModelBuilderExtensions.cs` and `RootViewProfile.cs` under RR-MB-0006-02; only already repo-used hosting/test packages referenced; canonical docs, package READMEs, root README, and AI-context resource updated | pass |

## 2. Verification bundle [core]

| Check | Command | Result | Output |
|---|---|---|---|
| C-1 | `dotnet build Cascade.Esdm.slnx --configuration Release --no-restore` | 0 errors; 25 warnings in existing contract/write-model/test/package-tooling categories, none in new files | terminal |
| C-2 | `dotnet test Cascade.Esdm.slnx --configuration Release --no-build` | 647 passed, 0 failed: Contracts 124, SharedKernel 13, ReadModel 129, EventExtractor 100, WriteModel 281 | terminal |
| C-3 | `./build-local.ps1 -SkipTests` using locally installed PowerShell 7.4.6 | Green; package-references pack path completed and `CascadeEsdm.Contracts` remains explicitly referenced only by `CascadeEsdm.SharedKernel.Abstractions` | terminal / ignored `artifacts/*.nupkg` |
| C-4 | `./build-local.ps1` using locally installed PowerShell 7.4.6 | Green; restore, package-mode tests and scripted pack completed successfully | terminal / ignored `artifacts/*.nupkg` |
| Coverage | `dotnet test tests/CascadeEsdm.ReadModel.Tests/CascadeEsdm.ReadModel.Tests.csproj --configuration Release --no-build --collect:"XPlat Code Coverage"` | 129 passed, 0 failed; new-component coverage 100% line (229/229), 99.09% branch (109/110) after deduplicating cobertura entries by file/line | terminal / generated cobertura parsed then removed |
| Live legacy-composition search | `grep -R --exclude-dir=bin --exclude-dir=obj --exclude-dir=TestResults -E "WithViews\|ViewBuilder" src tests docs README.md` | No matches in live code, tests, docs, or root README; historical ASE artifacts may still mention the removed API as history | terminal |
| Azure Service Bus package spot-check | `dotnet pack src/infrastructure/CascadeEsdm.Messaging.AzureServiceBus/CascadeEsdm.Messaging.AzureServiceBus.csproj --configuration Release --output ./artifacts /p:Version=1.0.0-local /p:UseProjectReferences=false /p:CascadeVersion=1.0.0-local` | Green in the scripted pack path; nuspec includes the new description and dependencies on `CascadeEsdm.SharedKernel`, `CascadeEsdm.WriteModel.Abstractions`, and `Azure.Messaging.ServiceBus` | terminal / ignored `artifacts/CascadeEsdm.Messaging.AzureServiceBus.1.0.0-local.nupkg` |

- **New tests added:** 70 net new test cases in `CascadeEsdm.ReadModel.Tests` (read-model test count increased from 59 to 129), including the Testcontainers integration test.
- **Edge and failure cases covered:** duplicate listener/view/subscription; missing topic/views/factory/projector; receiver factory validation and session/non-session construction; receiver start failure cleanup; all projection outcomes; invalid/null JSON; projector resolution/execution failures; scoped projector lifetime; custom serialisation; independent receiver pipelines; async-only scoped dependency disposal; first/repeated projection registration; invalid view/container types; assembly scanning; missing notification service; decorated closed projector resolution; profile-configuration discovery; constructor guards.
- **Property-style checks:** outcome-to-settlement theory coverage across every `ProjectionOutcome`; per-view receiver creation verifies exact topic/subscription pairs and invocation counts.
- **Relevant logs:** Testcontainers Service Bus emulator started with dedicated `projection-stream` topic and session-enabled `ProjectionViewA`/`ProjectionViewB` subscriptions; the integration assertion completed in the normal test run and in C-4.

## 3. Engineering hygiene evidence [core]

- **Lint / static analysis:** no compiler warnings are reported from new production or test files; remaining warnings match existing contract/write-model/test/package-tooling warning categories.
- **Complexity signals:** listener settlement is concentrated in one small hosted service; transport construction remains behind the receiver factory; builders mirror existing validation style; composition registration remains centralized in `UsingProjection`.
- **Change coherence** (touch set matches scope): production additions are limited to `CascadeEsdm.ReadModel`, `CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Messaging`, and `CascadeEsdm.Messaging.AzureServiceBus`; bounded production modifications are limited to read-model composition files authorized by RR-MB-0006-02; tests are limited to `CascadeEsdm.ReadModel.Tests`; documentation/package metadata, AI-context, and ASE governance artifacts account for the remaining diff.
- **Style adherence:** file-scoped namespaces, explicit constructors/guard clauses, neighboring builder naming, xUnit + FluentAssertions + NSubstitute, Testcontainers configuration consistent with existing functional tests.

## 4. Rationale and trade-offs [core]

- **What was done:** added `IMessageReceiverFactory`; added Azure Service Bus receiver-factory construction/bootstrap; added the hosted projection listener, per-view endpoint abstraction, builder and `ReadModelBuilder` extension; added unit/integration coverage and public documentation. Under RR-MB-0006-02, removed legacy `WithViews`/`ViewBuilder`; added `ProjectionBuilder`/`UsingProjection`; registered closed per-view projectors before the existing decorator chain; added profile-configuration discovery and singleton per-view event registration needed for the approved composition to resolve and populate correctly.
- **Why this approach:** a factory preserves transport neutrality while allowing the listener itself to enforce one topic and unique per-view subscriptions. Azure Service Bus construction stays in the infrastructure package. Scoped projector resolution matches read-model dependency lifetimes. `Replay` dead-letters because replay orchestration is explicitly out of scope. `UsingProjection` replaces a legacy composition path that could not start in a standard host and gives the new listener a coherent bootstrap path.
- **Alternatives considered and why rejected:** requiring consumers to pre-register keyed receivers per view was rejected because the listener could not enforce the single-topic/unique-subscription invariant and bootstrapping would be repetitive; constructing Service Bus processors directly in `CascadeEsdm.ReadModel` was rejected because it would couple the read model to one transport and break package layering; repairing `WithViews` in place was explicitly rejected because the repo owner considers it obsolete and knows of no wild usage; manual projector registration was rejected as inconsistent with fluent bootstrapping.
- **Divergence from conceptual plan:** one approved divergence: the original additive-only composition constraint was amended by RR-MB-0006-02 to remove/replace the legacy composition API. Exact API names, session opt-in, subscription derivation, internal helpers, and coverage command were otherwise inside the approved autonomy envelope.

## 5. Plan ledger [extend]

| Conceptual plan checkpoint | Executed | Divergence | Rationale / RR |
|---|---|---|---|
| 1. Abstractions, listener, receiver factory, and fluent bootstrap compile with no production behavior changes outside active RR scope | yes | approved composition replacement | RR-MB-0006-02 |
| 2. Unit tests green for validation, receiver creation, dispatch, settlement, dead-letter propagation, serialisation override, scoped resolution, and start/stop fan-out | yes | none | additional resolution/custom-serialisation/scoped tests were routine coverage strengthening inside existing ACs |
| 3. Testcontainers integration test green across all registered per-view subscriptions/projectors | yes | none | — |
| 4. Coverage evidence confirms >95% line/branch coverage of new components | yes | none | 100% line, 99.09% branch |
| 5. WR-cascade-dotnet C-1/C-2 green; C-3/C-4 run because project files changed and risk is medium | yes | none | PowerShell was not preinstalled; PowerShell 7.4.6 was installed locally outside the repo to run the unmodified script |
| Authorized pre-existing `ViewBuilder.Views` initialization fix | yes, then superseded in effect | approved scope exception | RR-MB-0006-01; implemented in `a897836`, then removed with `ViewBuilder` under RR-MB-0006-02 |
| Replace `WithViews`/`ViewBuilder` with `UsingProjection`/`ProjectionBuilder` | yes | approved public API removal/replacement | RR-MB-0006-02; regression coverage resolves decorated closed projector pipeline |
| Fix review-discovered composition dependency defects without decorator redesign | yes | routine correction inside RR scope | `202c3db`; profile configuration discovery/`IEnumerable` injection and singleton event-register lifetime |

## 6. Exploration archive [extend]

| Experiment / approach | Outcome | Key measurement | Pointer |
|---|---|---|---|
| Pre-registering one keyed receiver per view | rejected conceptually | cannot enforce single-topic/unique-subscription invariant centrally | MB-0006 §2 / CP-MB-0006 |
| Constructing Azure Service Bus processors in the read model | rejected conceptually | couples read model to one transport and breaks layering | MB-0006 §2 / CP-MB-0006 |
| Session-enabled Testcontainers subscriptions for both views | passed | one sessioned envelope reached both mocked projectors | `ProjectionListenerIntegrationTests` |
| Keeping original `WithViews` composition | rejected | uninitialized list first, then invalid open-generic factory when decorators applied | CRP-MB-0006-01 / CRP-MB-0006-02 |
| Repairing `WithViews` in place | rejected by repo owner | obsolete API; no known wild usage | CRP-MB-0006-02 / RR-MB-0006-02 |
| Scoped `IViewEventRegister<>` in replacement composition | corrected | singleton AutoMapper configuration could not resolve/share scoped register; singleton register passed regression test | `202c3db` / `ProjectionBuilderTests` |
| Missing profile-configuration registration in replacement composition | corrected | projection event mappings were absent until concrete configurations were discovered and registered; regression now sees `ProjectionTestEvent` | `202c3db` / `ProjectionBuilderTests` |
| `dotnet tool install --global PowerShell` | failed | package lacks `DotnetToolSettings.xml` | terminal; superseded by local tarball install |
| PowerShell 7.4.6 tarball under `~/.local/powershell` | passed | both `build-local.ps1` modes completed green | terminal |

## 7. Machine-readable manifest [extend]

```yaml
evidence:
  - id: E-1
    type: test-run
    pointer: terminal — dotnet test Cascade.Esdm.slnx --configuration Release --no-build (647 passed, 0 failed)
    access: internal
  - id: E-2
    type: test-run
    pointer: terminal — CascadeEsdm.ReadModel.Tests coverage run (129 passed; new components 229/229 lines, 109/110 branches deduplicated)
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
  - id: E-6
    type: pr-check
    pointer: PR #44 checks on reviewed implementation commit 202c3db — Build and Test, codecov/patch, Devin Review green
    access: internal
```

## 8. Audit trail [extend]

- **Mission Brief:** MB-0006@2
- **Workflow Runbook:** WR-cascade-dotnet@3
- **Mission Runbook:** none
- **Mentorship Packs:** MP-MB-0006@2, derived from MP-cascade-core@3
- **Resolution Records:** RR-MB-0006-01 (active), authorizing the minimal pre-existing `ViewBuilder.Views` initialization fix that was later superseded in effect by removal; RR-MB-0006-02 (active), authorizing removal of `WithViews`/`ViewBuilder` and implementation of `UsingProjection`
- **Consultation Request Packs raised:** CRP-MB-0006-01 (resolved by RR-MB-0006-01), raised because fixing the pre-existing uninitialized `ViewBuilder.Views` list crossed the original no-existing-production-change boundary; CRP-MB-0006-02 (resolved by RR-MB-0006-02), raised because the standard `WithViews` host then failed on invalid open-generic projector factory registration
- **Key tool outputs / logs / traces:** CP-MB-0006, local terminal evidence above, branch `devin/1797236375-projection-listener`, PR #44 review rounds through `202c3db`

## 9. Risk and rollout plan [core]

- **Blast radius:** additive public API for projection listening (`IMessageReceiverFactory`, `UsingAzureServiceBusReceiverFactory`, `ServiceBusReceiverFactoryBuilder`, `AddProjectionListener`, and `ProjectionListenerBuilder`) plus the intentionally approved public API replacement from `WithViews`/`ViewBuilder` to `UsingProjection`/`ProjectionBuilder`. Existing listener/publisher/projector runtime implementations are otherwise untouched; decorator implementations and ordering are preserved.
- **Backward compatibility:** projection listening is fully opt-in; consumers that do not call `AddProjectionListener` receive no additional hosted service. No persisted or wire format changed. Removing `WithViews`/`ViewBuilder` is a deliberate source-level breaking API change accepted by the repo owner because no known wild usage exists; any private consumer of that API must migrate to `UsingProjection` when upgrading.
- **Rollout steps:** merge to `develop`; consumers create matching topic subscriptions and opt in through fluent configuration. Projection consumers configure views through `UsingProjection` and listener subscriptions through `AddProjectionListener`. Package publication remains governed by the existing release workflow.
- **Rollback plan:** revert the merge commit. Because the listener is opt-in, rollback does not alter consumers that never enabled it; consumers that did enable it must remove the listener configuration before or with the revert. Any consumer that migrated from `WithViews` to `UsingProjection` would need to restore or reimplement the old composition path if rolling forward is impossible.
- **Open risks:** delivery remains at-least-once, so projectors must tolerate duplicates; subscriptions are not auto-created; `Replay` currently dead-letters by design until the planned decorator/replay mission; assembly scanning for `ViewProfileConfiguration<TView>` is intentionally conventional and documented.

## 10. Compliance, access, and retention notes [extend]

- **Access control / redaction:** no secrets added; only emulator connection strings supplied at runtime by Testcontainers.
- **Data-handling constraints:** dead-letter reasons use the existing exception-chain formatter; message payloads are not copied into new logging or exception text.
- **Retention expectations:** normal repository and CI artifact retention.

## 11. Integration readiness and timing [extend]

- **Dependencies:** no new external dependency beyond the approved direct `Microsoft.Extensions.Hosting.Abstractions` reference in `CascadeEsdm.ReadModel`; test projects use `Testcontainers.ServiceBus` and `Microsoft.Extensions.DependencyInjection`, both already used in the repository at the same versions.
- **Compatibility notes:** shared abstractions remain `netstandard2.1;net10.0`; `CascadeEsdm.ReadModel` remains `net10.0`-only; Azure Service Bus infrastructure remains on its existing target framework configuration.
- **Recommended sequencing:** land independently after owner acceptance. Follow-up decorator/replay work should be a separate mission.
- **Flags:** deliberate source-level removal of legacy `WithViews`/`ViewBuilder`, explicitly accepted through RR-MB-0006-02.
