---
id: MRP-MB-0006
title: Projection listener — Service Bus topic to view projectors
mission: MB-0006@4
runbook: WR-cascade-dotnet@3
mission_runbook: none
mentorship: MP-MB-0006@3
mentorship_packs:
  - MP-cascade-core@3
resolutions:
  - RR-MB-0006-01
  - RR-MB-0006-02
  - RR-MB-0006-03
  - RR-MB-0006-04
  - RR-MB-0006-05
readiness: code-complete
branch: devin/1797236375-projection-listener
reviewed_commit: e55bad6c447d2e89a6a4ce91dcc7f6c582b4c7a2
pr: https://github.com/tsgenge/cascade/pull/44
risk_tier: medium
created: 2026-12-14
review_outcome: pending
review_resolution: none
---

# MRP-MB-0006: Projection listener — Service Bus topic to view projectors

## Summary [core]

Code-complete implementation evidence is available, but final merge-readiness judgment is blocked by open CRP-MB-0006-06. All 11 acceptance properties have passing evidence under MB-0006@4 as amended by active RR-MB-0006-01 through RR-MB-0006-05; implementation-head CI passed the full 678-test suite including the Service Bus Testcontainers integration test. However, Devin Review subsequently identified that the approved exactly-one view-container model exposes a pre-existing document-identity collision: two views sharing logical row ID and partition overwrite one another because view type is not part of Cosmos item identity. A durable fix may change persisted document identity/partitioning or reopen the exactly-one-container contract, so repo-owner decision is required before final judgment.
Adds an opt-in hosted projection listener that fans one published event topic out to per-view subscriptions and scoped `IViewProjector<TView>` instances, with outcome/exception-based settlement and a transport-neutral receiver factory implemented for Azure Service Bus. As separately approved, replaces the obsolete nonfunctional `WithViews`/`ViewBuilder` composition path with containerless `UsingProjection`/`ProjectionBuilder`, closed per-view decorated projector registration, exactly-one same-assembly view-profile configuration validation collated into one `AggregateException`, and infrastructure-owned view-container selection through `IViewContainerDefinition` plus Cosmos `WithViewContainer<TContainer>()`.
Verification: Release build green; 657 local non-functional tests passed, 0 failed; implementation-head CI passed 678/678 tests including the integration test; mission-scope production coverage is 100% line (466/466 deduplicated file/lines) and 99.48% branch (193/194); C-1/C-2(non-functional)/C-3 green. C-4 was green before the RR-MB-0006-04/05 correction and the package-reference pack path was re-verified afterward through C-3.
Decision needed: first resolve CRP-MB-0006-06; only then request repo-owner judgment of `accept`, `changes required`, or `reject` for this MRP.

## Review history [core]

| Reviewed commit | Reviewer | Date | Judgment | Resolution Record | Blocker or disposition |
|---|---|---|---|---|---|
| e55bad6c447d2e89a6a4ce91dcc7f6c582b4c7a2 | pending | pending | pending | none | blocked pending CRP-MB-0006-06 shared view-container identity decision |

## 1. Scope-to-proof map [core]

| Acceptance property | Check | Evidence | Status |
|---|---|---|---|
| AC-1: one `ProjectionListener` is registered as an `IHostedService`; duplicate registration throws a clear `InvalidOperationException` | Unit tests for registration count and duplicate builder invocation | `ProjectionListenerBuilderTests.Build_WhenValid_RegistersOneHostedService`; `Build_WhenCalledTwice_ThrowsInvalidOperationException`; `AddProjectionListener_WhenValid_ReturnsBuilderAndRegistersHostedService` | pass |
| AC-2: `.AddView<TView>()` registers individual views; re-adding a view throws before host startup | Unit tests for duplicate view and subscription validation | `ProjectionListenerBuilderTests.AddView_WhenViewAddedTwice_ThrowsInvalidOperationException`; `AddView_WhenSubscriptionAlreadyUsedIgnoringCase_ThrowsInvalidOperationException`; `AddView_WhenSubscriptionWhitespace_ThrowsArgumentException` | pass |
| AC-3: one required topic and at least one view; exactly one receiver per view on that topic with unique default/overridden subscriptions | Unit tests resolving the hosted service through a receiver-factory substitute | `Build_WhenTopicMissing_ThrowsInvalidOperationException`; `Build_WhenNoViews_ThrowsInvalidOperationException`; `Build_WhenResolved_CreatesOneReceiverPerViewOnSameTopicWithViewSubscriptions` verifies `CreateReceiver("events", nameof(ProjectionViewA))` and `CreateReceiver("events", "custom-b")` once each | pass |
| AC-4: hosted service starts/stops all receivers and stops already-started receivers when a later start fails | Unit tests with receiver substitutes | `ProjectionListenerTests.StartAsync_StartsEveryReceiver`; `StopAsync_StopsEveryReceiver`; `StartAsync_WhenLaterReceiverFails_StopsAlreadyStartedReceivers`; stop-failure correction coverage verifies every receiver stop is attempted and multiple failures aggregate | pass |
| AC-5: each message deserialises an `EventEnvelope` with bus defaults or supplied settings, resolves scoped `IViewProjector<TView>`, and invokes `ProjectAsync` | Unit tests for projector invocation, scoped lifetime, custom serialisation; integration test for default bus serialisation | `HandleMessage_InvokesMatchingProjectorWithDeserialisedEnvelope`; `HandleMessage_WhenProjectorIsScoped_CreatesANewScopePerMessage`; `HandleMessage_WhenCustomSerialisationSettingsSupplied_UsesThem`; integration test uses `DefaultSerialisationSettings.ForMessageBus()` end-to-end | pass |
| AC-6: Success/Stale/NotApplicable/RecordNotFound complete; Faulted/Replay dead-letter with outcome reason | Theory tests over all outcomes | `HandleMessage_WhenProjectionOutcomeDoesNotFault_CompletesMessage` for completing outcomes; `HandleMessage_WhenProjectionOutcomeCannotComplete_DeadLettersWithOutcomeReason` for `Faulted` and `Replay` | pass |
| AC-7: deserialisation, projector-resolution, and projector exceptions dead-letter with an exception chain suitable for `DeadLetterMessageFormatter` | Unit tests for each exception source | `HandleMessage_WhenProjectorThrows_DeadLettersWithThrownExceptionInReasonChain`; `HandleMessage_WhenProjectorResolutionFails_DeadLettersWithResolutionExceptionInReasonChain`; `HandleMessage_WhenBodyIsInvalidJson_DeadLettersMessage`; `HandleMessage_WhenEnvelopeDeserialisesNull_DeadLettersMessage` | pass |
| AC-8: an exception in one receiver pipeline does not prevent other view receivers from projecting the same topic message | Unit test with one throwing and one succeeding projector on independent receivers | `HandleMessage_WhenOneProjectorThrows_OtherReceiverPipelineStillProjects` | pass |
| AC-9: Testcontainers Azure Service Bus integration publishes one `EventEnvelope` and invokes every registered mocked projector with an equivalent envelope | Functional integration test against the emulator | `ProjectionListenerIntegrationTests.ProjectionListener_WhenEventEnvelopePublished_InvokesEveryRegisteredViewProjector` passed in implementation-head GitHub run `50772023090` on `e55bad6`; one message to `projection-stream` reached both `ProjectionViewA` and `ProjectionViewB` session subscriptions. The full implementation-head suite passed 678/678 | pass |
| AC-10: >95% unit coverage for new components or exact tooling limitation | Coverlet/`XPlat Code Coverage` runs, cobertura parsed for new/replacement production files and bounded modified composition files, deduplicated by file/line | Executable coverage: 100% line (466/466), 99.48% branch (193/194); `IMessageReceiverFactory` and `IViewContainerDefinition` are interface-only and have no executable lines. No tooling limitation | pass |
| AC-11, as amended by RR-MB-0006-01 through RR-MB-0006-05: build/test green; no existing production implementations changed except the bounded legacy composition, configuration-validation, and infrastructure-owned view-container changes; no unapproved external dependencies; docs updated | C-1/C-2(non-functional)/C-3, prior C-4, diff inspection, live-reference search, docs diff | C-1 build 0 errors; local non-functional tests 657 passed/0 failed; C-3 green post-RR-MB-0006-04/05; C-4 green pre-correction with package path re-verified after; legacy `ViewBuilder`/`WithViews` is removed and replaced by containerless `ProjectionBuilder`/`UsingProjection`; bounded existing-file changes are limited to `ReadModelBuilderExtensions.cs`, `RootViewProfile.cs`, `ViewProjectionStore.cs`, and `CosmosStorageBuilder.cs` under active RRs; only already repo-used hosting/test packages referenced; canonical docs, package READMEs, root README, and AI-context resource updated | pass |

## 2. Verification bundle [core]

| Check | Command | Result | Output |
|---|---|---|---|
| C-1 | `dotnet build Cascade.Esdm.slnx --configuration Release --no-restore` | 0 errors; 23 warnings in existing contract/write-model/test/package-tooling categories, none in new files | `/tmp/mb6-rr45-final-build.log` |
| C-2 local non-functional suite | Project-level Release `--no-build` runs for Contracts, SharedKernel, ReadModel (filtered to exclude `FunctionalTests`), EventExtractor, and WriteModel (filtered to exclude `FunctionalTests`) | 657 passed, 0 failed: Contracts 124, SharedKernel 13, ReadModel 152, EventExtractor 100, WriteModel 268 | `/tmp/mb6-rr45-contracts-tests.log`, `/tmp/mb6-rr45-shared-tests.log`, `/tmp/mb6-rr45-read-coverage.log`, `/tmp/mb6-rr45-eventextractor-tests.log`, `/tmp/mb6-rr45-write-coverage.log` |
| C-3 | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./build-local.ps1 -SkipTests -Version 1.0.0-local-mb6006rr45` | Green; package-references pack path completed after the RR-MB-0006-04/05 API changes | `/tmp/mb6-rr45-build-local-skiptests.log` / ignored `artifacts/*.nupkg` |
| C-4 | `powershell.exe -NoProfile -ExecutionPolicy Bypass -File ./build-local.ps1 -Version 1.0.0-local-mb6006` | Green before RR-MB-0006-04/05; restore, package-mode tests and scripted pack completed successfully. Docker is unavailable locally afterward, so the full unfiltered local script cannot currently rerun; the post-correction package path was re-verified through C-3 and current-head test confirmation is PR CI | `/tmp/mb6-rr3-build-local.log` / ignored `artifacts/*.nupkg` |
| Integration | unfiltered CI `dotnet test --configuration Release --no-build --verbosity normal --logger trx --collect:"XPlat Code Coverage"` in GitHub run `50772023090` on implementation head `e55bad6` | `ProjectionListenerIntegrationTests.ProjectionListener_WhenEventEnvelopePublished_InvokesEveryRegisteredViewProjector` passed in about 2 seconds; full suite passed 678/678 | GitHub Actions run `50772023090`; prior explicit local/Docker-capable filter evidence in `/tmp/mb6-rr3-integration.log` |
| Coverage | ReadModel and WriteModel filtered Release `--no-build --collect:"XPlat Code Coverage"` runs | ReadModel 152 passed/0 failed; WriteModel 268 passed/0 failed; mission-scope production coverage 100% line (466/466), 99.48% branch (193/194) after deduplicating cobertura entries by file/line | `/tmp/mb6-rr45-read-coverage.log`, `/tmp/mb6-rr45-write-coverage.log` / generated cobertura parsed then removed |
| Live legacy-composition search | `grep -R --exclude-dir=bin --exclude-dir=obj --exclude-dir=TestResults -E "WithViews\|ViewBuilder" src tests docs README.md` | No matches in live code, tests, docs, or root README; historical ASE artifacts may still mention the removed API as history | terminal |
| Live stale-container-composition search | searches for container-carrying `AddView` forms, container resolver delegates, and “at least one” profile-configuration wording across `src`, `tests`, `docs`, package READMEs, root README, and AI-context | No stale live examples or wording; documentation now uses Cosmos `WithViewContainer<TContainer>()`, containerless projection `AddView` forms, and exactly-one configuration language | terminal |
| Azure Service Bus package spot-check | `dotnet pack src/infrastructure/CascadeEsdm.Messaging.AzureServiceBus/CascadeEsdm.Messaging.AzureServiceBus.csproj --configuration Release --output ./artifacts /p:Version=1.0.0-local /p:UseProjectReferences=false /p:CascadeVersion=1.0.0-local` | Green in the earlier scripted pack path; nuspec includes the description and dependencies on `CascadeEsdm.SharedKernel`, `CascadeEsdm.WriteModel.Abstractions`, and `Azure.Messaging.ServiceBus` | terminal / ignored package artifacts |

- **New tests added:** read-model tests increased from the pre-mission count of 59 to 153 total including the integration test (152 non-functional locally), covering listener, receiver factory, composition, projection-store constraint, and configuration/container validation behavior; seven Cosmos storage-composition tests were added for `WithViewContainer` registration and constructor guard coverage.
- **Edge and failure cases covered:** duplicate listener/view/subscription; missing topic/views/factory/projector; receiver factory validation and session/non-session construction; receiver start failure cleanup; receiver stop failure fan-out and aggregation; all projection outcomes; invalid/null JSON; projector resolution/execution failures; scoped projector lifetime; custom serialisation; independent receiver pipelines; async-only scoped dependency disposal; first/repeated projection registration; invalid view types; assembly scanning; missing notification service; decorated closed projector resolution; zero, multiple, mixed, and duplicate-type profile-configuration violations; deterministic collated `AggregateException` output; configurations outside the view assembly; zero/multiple/instance/factory view-container registrations; use of the registered marker implementation type; event-stream/view-container marker distinction; Cosmos `WithViewContainer` registration; constructor guards.
- **Property-style checks:** outcome-to-settlement theory coverage across every `ProjectionOutcome`; per-view receiver creation verifies exact topic/subscription pairs and invocation counts; configuration/cardinality violations are collated across all views rather than stopping at the first invalid view.
- **Relevant logs:** Testcontainers Service Bus emulator started with dedicated `projection-stream` topic and session-enabled `ProjectionViewA`/`ProjectionViewB` subscriptions; implementation-head GitHub run `50772023090` passed the integration test and full 678-test suite. Local Docker remains unavailable, but current implementation-head confirmation is no longer blocked on the local machine.

## 3. Engineering hygiene evidence [core]

- **Lint / static analysis:** no compiler warnings are reported from new production or test files; remaining warnings match existing contract/write-model/test/package-tooling warning categories.
- **Complexity signals:** listener settlement is concentrated in one small hosted service; transport construction remains behind the receiver factory; builders mirror existing validation style; composition registration remains centralized in `UsingProjection`; view-container discovery is a small single-marker registration scan at the composition boundary.
- **Change coherence** (touch set matches scope): production additions are limited to `CascadeEsdm.ReadModel`, `CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Messaging`, `CascadeEsdm.SharedKernel.Abstractions/Infrastructure/Storage`, and `CascadeEsdm.Messaging.AzureServiceBus`; bounded production modifications are limited to read-model composition/configuration/store files and Cosmos storage composition authorized by RR-MB-0006-02 through RR-MB-0006-05; tests are limited to `CascadeEsdm.ReadModel.Tests` and the Cosmos composition test addition in `CascadeEsdm.WriteModel.Tests`; documentation/package metadata, AI-context, and ASE governance artifacts account for the remaining diff.
- **Style adherence:** file-scoped namespaces, explicit constructors/guard clauses, neighboring builder naming, xUnit + FluentAssertions + NSubstitute, Testcontainers configuration consistent with existing functional tests.

## 4. Rationale and trade-offs [core]

- **What was done:** added `IMessageReceiverFactory`; added Azure Service Bus receiver-factory construction/bootstrap; added the hosted projection listener, per-view endpoint abstraction, builder and `ReadModelBuilder` extension; added unit/integration coverage and public documentation. Under RR-MB-0006-02, removed legacy `WithViews`/`ViewBuilder`; added `ProjectionBuilder`/`UsingProjection`; registered closed per-view projectors before the existing decorator chain. Under RR-MB-0006-03/04, retained profile-configuration discovery and singleton per-view event registration, constrained configurations to the view assembly, and enforced exactly one concrete configuration per view with deterministic collated `AggregateException` bootstrapping failure. Under RR-MB-0006-05, added `IViewContainerDefinition`, Cosmos `WithViewContainer<TContainer>()`, containerless projection view registration, exactly-one marker registration validation, and narrowed `ViewProjectionStore` to the view-container marker.
- **Why this approach:** a factory preserves transport neutrality while allowing the listener itself to enforce one topic and unique per-view subscriptions. Azure Service Bus construction stays in the infrastructure package. Scoped projector resolution matches read-model dependency lifetimes. `Replay` dead-letters because replay orchestration is explicitly out of scope. `UsingProjection` replaces a legacy composition path that could not start in a standard host and gives the new listener a coherent bootstrap path. Exactly-one profile configuration prevents ambiguous or incomplete projection mapping from failing later in production. Infrastructure-owned view-container selection places Cosmos container choice in Cosmos bootstrap while keeping read composition independent of a concrete container type.
- **Alternatives considered and why rejected:** requiring consumers to pre-register keyed receivers per view was rejected because the listener could not enforce the single-topic/unique-subscription invariant and bootstrapping would be repetitive; constructing Service Bus processors directly in `CascadeEsdm.ReadModel` was rejected because it would couple the read model to one transport and break package layering; repairing `WithViews` in place was explicitly rejected because the repo owner considers it obsolete and knows of no wild usage; manual projector registration was rejected as inconsistent with fluent bootstrapping; leaving container selection in read composition was rejected because it is infrastructure-owned; a provider-owned persistence factory was rejected as too broad for this mission.
- **Divergence from conceptual plan:** approved divergences: the original additive-only composition constraint was amended by RR-MB-0006-02 to remove/replace the legacy composition API, by RR-MB-0006-03/04 to enforce same-assembly exactly-one profile configuration, and by RR-MB-0006-05 to move view-container selection into infrastructure composition. Exact API names, session opt-in, subscription derivation, internal helpers, and coverage command were otherwise inside the approved autonomy envelope.

## 5. Plan ledger [extend]

| Conceptual plan checkpoint | Executed | Divergence | Rationale / RR |
|---|---|---|---|
| 1. Abstractions, listener, receiver factory, and fluent bootstrap compile with no production behavior changes outside active RR scope | yes | approved composition replacement and infrastructure-owned container correction | RR-MB-0006-02 / RR-MB-0006-05 |
| 2. Unit tests green for validation, receiver creation, dispatch, settlement, dead-letter propagation, serialisation override, scoped resolution, and start/stop fan-out | yes | none | additional resolution/custom-serialisation/scoped/stop-failure tests were routine coverage strengthening inside existing ACs |
| 3. Testcontainers integration test green across all registered per-view subscriptions/projectors | yes | current-head local rerun unavailable | passed explicitly pre-RR-MB-0006-04/05; those corrections do not touch the listener integration path; PR CI supplies current-head Docker-capable confirmation |
| 4. Coverage evidence confirms >95% line/branch coverage of new components | yes | none | 100% line, 99.48% branch |
| 5. WR-cascade-dotnet C-1/C-2 green; C-3/C-4 run because project files changed and risk is medium | yes | post-correction C-4 constrained by unavailable Docker | C-1/C-2(non-functional)/C-3 green post-correction; C-4 green pre-correction and package path re-verified after |
| Authorized pre-existing `ViewBuilder.Views` initialization fix | yes, then superseded in effect | approved scope exception | RR-MB-0006-01; implemented in `a897836`, then removed with `ViewBuilder` under RR-MB-0006-02 |
| Replace `WithViews`/`ViewBuilder` with `UsingProjection`/`ProjectionBuilder` | yes | approved public API removal/replacement | RR-MB-0006-02; regression coverage resolves decorated closed projector pipeline |
| Fix review-discovered composition dependency defects without decorator redesign | yes, then hardened | approved through RR-MB-0006-03/04 | `202c3db` retained for discovery/`IEnumerable` injection and singleton event-register lifetime; subsequent records hardened cardinality/collation |
| Require same-assembly view-profile configurations with bootstrapping failure | yes | approved behavior addition inside composition correction | RR-MB-0006-03/04; exactly-one concrete configuration is enforced per view and violations are collated into one deterministic `AggregateException` |
| Move view-container selection to infrastructure composition | yes | approved high-risk composition correction | RR-MB-0006-05; Cosmos owns `WithViewContainer<TContainer>()`, projection composition discovers exactly one `IViewContainerDefinition` implementation type |

## 6. Exploration archive [extend]

| Experiment / approach | Outcome | Key measurement | Pointer |
|---|---|---|---|
| Pre-registering one keyed receiver per view | rejected conceptually | cannot enforce single-topic/unique-subscription invariant centrally | MB-0006 §2 / CP-MB-0006 |
| Constructing Azure Service Bus processors in the read model | rejected conceptually | couples read model to one transport and breaks layering | MB-0006 §2 / CP-MB-0006 |
| Session-enabled Testcontainers subscriptions for both views | passed | one sessioned envelope reached both mocked projectors | `ProjectionListenerIntegrationTests` |
| Keeping original `WithViews` composition | rejected | uninitialized list first, then invalid open-generic factory when decorators applied | CRP-MB-0006-01 / CRP-MB-0006-02 |
| Repairing `WithViews` in place | rejected by repo owner | obsolete API; no known wild usage | CRP-MB-0006-02 / RR-MB-0006-02 |
| Scoped `IViewEventRegister<>` in replacement composition | corrected | singleton AutoMapper configuration could not resolve/share scoped register; singleton register passed regression test | `202c3db` / `ProjectionBuilderTests` |
| Missing profile-configuration registration in replacement composition | corrected and hardened | projection event mappings were absent until concrete configurations were discovered and registered; regression now sees `ProjectionTestEvent` | `202c3db` / `ProjectionBuilderTests` |
| Allowing views without profile configurations to start | rejected by repo owner | invalid views would fail late in production; bootstrapping now collates and throws configuration violations | CRP-MB-0006-03/04 / RR-MB-0006-03/04 |
| At-least-one profile-configuration cardinality | rejected by repo owner | multiple configurations are ambiguous; exactly one is required and zero/multiple violations are collated | CRP-MB-0006-04 / RR-MB-0006-04 |
| Keeping view-container selection in read composition | rejected by repo owner | container selection is infrastructure-owned | CRP-MB-0006-05 / RR-MB-0006-05 |
| Provider-owned persistence factory | rejected for this mission | broader shared-abstraction/provider contract refactor than necessary | CRP-MB-0006-05 / RR-MB-0006-05 |
| `dotnet tool install --global PowerShell` | failed | package lacks `DotnetToolSettings.xml` | terminal; superseded by local tarball install |
| PowerShell 7.4.6 tarball under `~/.local/powershell` | passed | both `build-local.ps1` modes completed green in earlier runs; post-correction C-3 also green | terminal |

## 7. Machine-readable manifest [extend]

```yaml
evidence:
  - id: E-1
    type: test-run
    pointer: terminal — local non-functional project test runs (657 passed, 0 failed)
    access: internal
  - id: E-2
    type: test-run
    pointer: terminal — ReadModel/WriteModel coverage runs (152 and 268 passed; mission-scope production files 466/466 lines, 193/194 branches deduplicated)
    access: internal
  - id: E-3
    type: log
    pointer: terminal — build-local.ps1 -SkipTests green after RR-MB-0006-04/05; full build-local.ps1 green before those composition corrections
    access: internal
  - id: E-4
    type: log
    pointer: terminal — Azure Service Bus package spot-check pack green
    access: internal
  - id: E-5
    type: test-run
    pointer: GitHub Actions run 50772023090 on implementation head e55bad6 — full suite 678/678 including ProjectionListenerIntegrationTests
    access: internal
  - id: E-6
    type: pr-check
    pointer: PR #44 Build and Test green on implementation head e55bad6; artifact head 661a9fa Build/Test, codecov/patch, and Devin Review checks green; final owner judgment blocked by open CRP-MB-0006-06
    access: internal
```

## 8. Audit trail [extend]

- **Mission Brief:** MB-0006@4
- **Workflow Runbook:** WR-cascade-dotnet@3
- **Mission Runbook:** none
- **Mentorship Packs:** MP-MB-0006@3, derived from MP-cascade-core@3
- **Resolution Records:** RR-MB-0006-01 (active), authorizing the minimal pre-existing `ViewBuilder.Views` initialization fix that was later superseded in effect by removal; RR-MB-0006-02 (active), authorizing removal of `WithViews`/`ViewBuilder` and implementation of `UsingProjection`; RR-MB-0006-03 (active), authorizing same-assembly profile-configuration discovery enforcement and collated bootstrapping failure; RR-MB-0006-04 (active), authorizing exactly-one profile-configuration cardinality and deterministic `AggregateException` collation; RR-MB-0006-05 (active), authorizing infrastructure-owned view-container composition through `IViewContainerDefinition` and Cosmos `WithViewContainer<TContainer>()`
- **Consultation Request Packs raised:** CRP-MB-0006-01 (resolved by RR-MB-0006-01), raised because fixing the pre-existing uninitialized `ViewBuilder.Views` list crossed the original no-existing-production-change boundary; CRP-MB-0006-02 (resolved by RR-MB-0006-02), raised because the standard `WithViews` host then failed on invalid open-generic projector factory registration; CRP-MB-0006-03 (resolved by RR-MB-0006-03), raised because the replacement composition still lacked a feasible profile-configuration resolution path; CRP-MB-0006-04 (resolved by RR-MB-0006-04), raised because review required exactly-one configuration cardinality rather than at-least-one validation; CRP-MB-0006-05 (resolved by RR-MB-0006-05), raised because review identified view-container selection as infrastructure-owned rather than read-composition-owned; CRP-MB-0006-06 (open), raised because the approved exactly-one view-container model exposes the pre-existing shared-container document identity collision and every durable fix crosses persisted-format/composition constraints
- **Key tool outputs / logs / traces:** CP-MB-0006, local terminal evidence above, branch `devin/1797236375-projection-listener`, PR #44 review rounds through `e55bad6`

## 9. Risk and rollout plan [core]

- **Blast radius:** additive public API for projection listening (`IMessageReceiverFactory`, `UsingAzureServiceBusReceiverFactory`, `ServiceBusReceiverFactoryBuilder`, `AddProjectionListener`, and `ProjectionListenerBuilder`) plus intentionally approved public API replacement from `WithViews`/`ViewBuilder` to containerless `UsingProjection`/`ProjectionBuilder` and infrastructure-owned view-container configuration. Existing listener/publisher/projector runtime implementations are otherwise untouched; decorator implementations and ordering are preserved.
- **Backward compatibility:** projection listening is fully opt-in; consumers that do not call `AddProjectionListener` receive no additional hosted service. No persisted or wire format changed. Removing `WithViews`/`ViewBuilder` is a deliberate source-level breaking API change accepted by the repo owner because no known wild usage exists; any private consumer of that API must migrate to `UsingProjection` when upgrading. `UsingProjection` no longer accepts per-view container arguments; projection consumers must configure exactly one `IViewContainerDefinition` through infrastructure, normally Cosmos `WithViewContainer<TContainer>()`. Every projected view must have exactly one concrete `ViewProfileConfiguration<TView>` in the view's own assembly or composition fails during bootstrapping.
- **Rollout steps:** merge to `develop`; consumers create matching topic subscriptions and opt in through fluent configuration. Projection consumers configure the view container in infrastructure, configure views through containerless `UsingProjection`, keep exactly one view-profile configuration in the same assembly as each view, and register listener subscriptions through `AddProjectionListener`. Package publication remains governed by the existing release workflow.
- **Rollback plan:** revert the merge commit. Because the listener is opt-in, rollback does not alter consumers that never enabled it; consumers that did enable it must remove the listener configuration before or with the revert. Any consumer that migrated from `WithViews` or container-carrying `UsingProjection` forms would need to restore or reimplement the old composition path if rolling forward is impossible.
- **Open risks:** delivery remains at-least-once, so projectors must tolerate duplicates; subscriptions are not auto-created; `Replay` currently dead-letters by design until the planned decorator/replay mission; assembly scanning for `ViewProfileConfiguration<TView>` is intentionally conventional, same-assembly constrained, exactly-one, fail-fast, and documented; exactly one view container is supported per application composition. **Blocking:** under that single-container model, views sharing logical row ID and partition currently overwrite one another because view type is not part of Cosmos item identity; CRP-MB-0006-06 must decide whether to accept/document that constraint, namespace document identity or partitions with migration/compatibility handling, or reopen the single-container composition model.

## 10. Compliance, access, and retention notes [extend]

- **Access control / redaction:** no secrets added; only emulator connection strings supplied at runtime by Testcontainers.
- **Data-handling constraints:** dead-letter reasons use the existing exception-chain formatter; message payloads are not copied into new logging or exception text.
- **Retention expectations:** normal repository and CI artifact retention.

## 11. Integration readiness and timing [extend]

- **Dependencies:** no new external dependency beyond the approved direct `Microsoft.Extensions.Hosting.Abstractions` reference in `CascadeEsdm.ReadModel`; test projects use `Testcontainers.ServiceBus` and `Microsoft.Extensions.DependencyInjection`, both already used in the repository at the same versions.
- **Compatibility notes:** shared abstractions remain `netstandard2.1;net10.0`; `CascadeEsdm.ReadModel` remains `net10.0`-only; Azure Service Bus and Cosmos infrastructure remain on their existing target framework configurations.
- **Recommended sequencing:** land independently after owner acceptance. Follow-up decorator/replay work should be a separate mission.
- **Flags:** deliberate source-level removal of legacy `WithViews`/`ViewBuilder`, explicitly accepted through RR-MB-0006-02; mandatory same-assembly exactly-one view-profile configuration with collated bootstrapping failure, explicitly accepted through RR-MB-0006-03/04; infrastructure-owned single view-container composition and containerless projection registration, explicitly accepted through RR-MB-0006-05.
