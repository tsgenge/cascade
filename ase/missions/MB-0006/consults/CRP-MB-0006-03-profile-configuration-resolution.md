---
id: CRP-MB-0006-03
title: Complete view-profile configuration resolution for UsingProjection
status: resolved
owner: Devin
target_role: Repo owner
risk_tier: medium
urgency: blocking
trigger: RR-MB-0006-02 §3 operational limits; pre-existing defect in the exact approved composition path
mission: MB-0006@2
continuity_pack: ase/missions/MB-0006/continuity/CP-MB-0006.md
resolution: RR-MB-0006-03
created: 2026-12-14
---

# CRP-MB-0006-03: Complete view-profile configuration resolution for UsingProjection

## Decision statement

Should MB-0006 complete the approved `UsingProjection` composition path by auto-discovering and registering view-profile configuration types inside the framework, require explicit consumer registration through a changed public/registered contract, or leave profile configuration resolution incomplete?

## Minimal context

- **Relevant brief excerpts:** MB-0006 requires projection-listener bootstrapping to be coherent and low-friction; RR-MB-0006-02 requires `UsingProjection` to register closed per-view projectors and regression coverage proving that a standard composition service provider can resolve the decorated closed `IViewProjector<TView>` pipeline.
- **Constraints:** do not redesign decorators, replay, distributed locking, notification, telemetry, or unrelated production behavior. RR-MB-0006-02 says additional pre-existing defects outside the exact replacement path require a new consult unless correction is routine and necessary to prove the approved behavior. This defect is in the exact replacement path, but the viable corrections choose different framework/API behavior, so the decision is escalated rather than inferred.
- **Impacted modules:** `src/read/CascadeEsdm.ReadModel/Composition/ReadModelBuilderExtensions.cs`, `src/read/CascadeEsdm.ReadModel/Composition/ProjectionBuilder.cs`, `src/read/CascadeEsdm.ReadModel/Projecting/Configuration/RootViewProfile.cs`, `src/read/CascadeEsdm.ReadModel/Projecting/Configuration/ViewProfileConfiguration.cs`, read-model composition tests, and canonical docs/AI-context examples.

## Options and trade-offs

### Option A: Framework auto-discovery with internal contracts unchanged

- **What:** keep `IViewProfileConfiguration<TView>` internal; change `RootViewProfile<TView>` to consume `IEnumerable<IViewProfileConfiguration<TView>>` rather than an array; during `UsingProjection`/`ProjectionBuilder` composition, scan each configured view's assembly for concrete `ViewProfileConfiguration<TView>` implementations and register them as the internal closed configuration interface before AutoMapper profiles are constructed. When no configuration exists, the enumerable resolves empty.
- **Pros:** no new public contract surface; package users can follow the existing docs by inheriting `ViewProfileConfiguration<TView>`; no manual DI knowledge of an internal interface is required; standard no-configuration composition also starts; multiple configurations per view remain possible.
- **Cons:** introduces assembly-scanning behavior for configuration types in addition to view scanning; may pick up unintended concrete configuration classes in the same assembly; scan order must be deterministic; composition-time reflection cost increases slightly.
- **Risk / cost / timeline:** medium-low risk; localized read-model composition/configuration change plus focused tests and docs clarification; no migration for consumers.
- **Blast radius:** read-model composition startup and AutoMapper profile construction for configured views.
- **Rollback:** revert the scan/registration and constructor-shape patch; no persistent data or external service state affected.

### Option B: Explicit consumer registration through a public registration contract

- **What:** expose a registration contract consumers can use — for example make `IViewProfileConfiguration<TView>` public, or change the root/profile pipeline to consume the public `ViewProfileConfiguration<TView>` base type and document explicit registration of configuration implementations. Add focused validation/docs and keep `UsingProjection` free of configuration scanning.
- **Pros:** explicit and predictable; no additional framework assembly scanning; consumers control exactly which configurations are active.
- **Cons:** expands or reshapes public API surface beyond the approved replacement; existing documentation currently presents configuration inheritance as sufficient and does not explain manual registration; every consumer must add repetitive registrations; making the internal interface public is a new compatibility commitment.
- **Risk / cost / timeline:** medium risk because public surface and consumer guidance change; implementation is small, but design/docs/test churn is broader than Option A.
- **Blast radius:** public composition/API contract and all package consumers that configure view projections.
- **Rollback:** revert the contract/documentation change; consumers may need to remove added registrations if already applied.

### Option C: Narrow no-configuration correction only, defer true configuration activation

- **What:** only change the constructor dependency to an empty-resolvable enumerable (or equivalent) so views without configurations can start; do not provide a working consumer registration/discovery path in this mission; document that profile configuration activation is deferred to a later mission.
- **Pros:** smallest production diff; avoids immediate API/design commitment.
- **Cons:** leaves the documented primary view-mapping mechanism unusable in a package consumer; does not truly satisfy the coherent composition goal; likely creates immediate follow-up work and misleading documentation.
- **Risk / cost / timeline:** low implementation cost but high product/correctness risk because standard documented projection configuration remains nonfunctional.
- **Blast radius:** all consumers that need event-to-view mapping configurations.
- **Rollback:** trivial code rollback, but the deferral decision would need explicit documentation/communication.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| Targeted repro at commit `67e16f6` after removing only the test's manual empty-array registration | test/repro | `UsingProjection_WhenComposed_CanResolveDecoratedClosedProjectorPipeline` fails: unable to resolve `IViewProfileConfiguration<ProjectionViewA>[]` while activating `RootViewProfile<ProjectionViewA>` | `/tmp/mb6-profile-repro.log`; repro exit 1 |
| Pre-fix regression test workaround at commit `67e16f6` | source inspection | test explicitly registered `Array.Empty<IViewProfileConfiguration<ProjectionViewA>>()`, which package consumers cannot naturally do because the interface is internal | `tests/CascadeEsdm.ReadModel.Tests/UnitTests/Composition/ProjectionBuilderTests.cs` line 168 at commit `67e16f6` |
| Pre-fix configuration contract shape | source inspection | `IViewProfileConfiguration<TView>` is internal; public `ViewProfileConfiguration<TView>` implements it explicitly; before commit `202c3db`, no production registration/discovery path existed | `src/read/CascadeEsdm.ReadModel/Projecting/Configuration/ViewProfileConfiguration.cs`; `RootViewProfile.cs` |
| Documentation promise | source inspection | docs instruct package users to inherit `ViewProfileConfiguration<TView>` and say the framework calls `Build` internally, but do not describe any feasible DI registration mechanism | `docs/ReadModel.md` Step 2; `src/tools/CascadeEsdm.AIContext/ai-context/cascade-esdm.md` same section |
| Devin Review state | review evidence | latest review resolution says the open-generic startup failure is resolved but identifies a distinct “current missing-profile configuration defect”; detailed finding publication is currently delayed by GitHub rate limiting | PR #44 review comment resolution id `4917129764` |

## Blast radius and rollback

- **What can break:** read-model host startup, AutoMapper profile construction, projection event mapping, or consumer composition if configuration discovery/registration is designed incorrectly.
- **Who is affected:** package consumers using `UsingProjection` and the projection listener; consumers with no custom profile configuration are also affected today because the array dependency is not empty-resolvable.
- **Rollback plan:** all options are localized source/docs/test changes with no persistent state. Revert the selected patch and restore commit `67e16f6` behavior if validation regresses.

## Recommendation and question

- **Recommended:** Option A, because it completes the approved fluent composition path without expanding public API surface and matches the existing documentation promise that the framework invokes profile configuration internally.
- **Question:** Approve Option A (framework auto-discovery/registration), Option B (explicit public registration contract), or Option C (narrow no-configuration correction and defer true activation)?

## Follow-up

- **2026-12-14 — raised partly retrospectively.** After this pack was drafted, the branch was found to contain commit `202c3db69f4c3346bd521c93c6871c10a4eaa88e` (“Fix projection composition dependency resolution”), authored by Devin AI through the PR review auto-fix path. That commit already applies the essence of Option A: it discovers concrete `ViewProfileConfiguration<TView>` implementations in each view's assembly, registers them through the internal closed interface, changes `RootViewProfile<TView>` from array to `IEnumerable<>`, and documents the discovery behavior. It also makes `IViewEventRegister<>` singleton, apparently addressing the second review finding that projection mapping otherwise cannot see events registered during singleton AutoMapper profile construction. Because this production behavior was applied without explicit repo-owner selection, it remains unapproved decision work. The practical question is now whether to confirm Option A and retain/validate commit `202c3db`, or choose Option B/C and revise or revert that commit accordingly.

- **2026-12-14 — Tim Genge, repo owner, direct answer to the CRP-MB-0006-03 question.** Exact words: “Option A, though note a View must have a configuration defined in the same assembly. If it cannot be resolved, collate and throw an collated exception listing all views added with AddView that did not have a configuration defined. without configuration, the view would be invalid. Not throwing an exception during bootstrapping leaves it open to late failure in production.” Response: this is a decision for Option A with a mandatory same-assembly configuration constraint and collated bootstrapping failure. Draft RR-MB-0006-03 has been created for medium-risk review/activation.

- **2026-12-14 — Tim Genge, repo owner, direct answer to the RR activation question.** Exact words/selection: “Approve and implement.” Response: RR-MB-0006-03 activated and implementation of the mandatory missing-configuration validation authorized.

<!-- Per reply, record speaker, date, source, exact words, response and outstanding question. -->
