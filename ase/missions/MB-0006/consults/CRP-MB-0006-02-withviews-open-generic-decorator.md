---
id: CRP-MB-0006-02
title: WithViews open-generic decorator registration prevents host startup
status: open
owner: Devin
target_role: Repo owner
risk_tier: medium
urgency: blocking
trigger: MB-0006 constraints — existing production changes outside RR-MB-0006-01 require explicit authorization; Devin Review BUG_pr-review-job-10d7b25ede1b4fc4a7b5402f998f225a_0001
mission: MB-0006@1
continuity_pack: ase/missions/MB-0006/continuity/CP-MB-0006.md
resolution: none
created: 2026-12-14
---

# CRP-MB-0006-02: WithViews open-generic decorator registration prevents host startup

## Decision statement

May MB-0006 make a second narrowly scoped correction to the pre-existing `WithViews` registration path so per-view projectors are registered as closed generics before decorators are applied, or must the mission avoid further existing-production changes and remove reliance on the standard `WithViews` flow?

## Minimal context

- **Relevant brief excerpts:** MB-0006 requires fluent bootstrapping consistent with the repo approach and originally forbade existing production changes. RR-MB-0006-01 authorized only initialization of `ViewBuilder.Views`; it explicitly did not authorize broader changes to existing production components.
- **Constraints:** no further existing production implementation/behavior change without explicit authorization; no decorator redesign, replay implementation, distributed-locking implementation, or telemetry redesign in this mission.
- **Impacted modules:** `src/read/CascadeEsdm.ReadModel/Composition/ReadModelBuilderExtensions.cs`, `src/shared/CascadeEsdm.SharedKernel/Composition/ServiceCollectionExtensions.cs` only as evidence, projection-listener documentation/validation guidance.

## Options and trade-offs

### Option A: Authorize a localized closed-generic `WithViews` projector registration fix

- **What:** in `WithViews`, register `IViewProjector<TView>`/`ViewProjector<TView>` closed for each view discovered by `ViewBuilder`, then apply the existing decorator chain to those closed registrations. Do not redesign decorators or change replay/locking/telemetry behavior.
- **Pros:** repairs the repo-standard composition path; keeps per-view projector lifetimes and existing decorator ordering intent; directly enables the projection listener to resolve scoped projectors in a real host; limited to one existing composition file plus focused tests.
- **Cons:** another explicit exception to the original no-existing-production-change boundary; changes registration shape/order in an existing production type.
- **Risk / cost / timeline:** medium-low implementation risk; estimated under one hour including focused tests and evidence refresh. Consumers currently cannot build this composition successfully, so no working consumer behavior is expected to depend on the failure.
- **Blast radius:** all consumers of `WithViews`; decorator dependencies such as notification, locking, telemetry, and logging must be registered as the existing design already expects.
- **Rollback:** revert the focused commit restoring the prior open-generic registration order.

### Option B: Preserve the boundary and remove `WithViews` reliance from MB-0006 documentation/guidance

- **What:** make no further existing-production change; revise projection-listener documentation and validation messages so they no longer present `WithViews` as the standard setup, and require consumers to register projectors manually.
- **Pros:** avoids further changes to existing production behavior.
- **Cons:** leaves the repo-standard read-model startup broken; manual projector registration is impractical because the built-in projector/decorator pipeline is internal and centralized in `WithViews`; the feature becomes inconsistent with the fluent bootstrapping required by the mission.
- **Risk / cost / timeline:** high adoption risk; small documentation cost, minutes, but significant consumer integration cost and likely follow-up rework.
- **Blast radius:** MB-0006 documentation and consumer-facing guidance; existing broken `WithViews` behavior remains unchanged.
- **Rollback:** restore the current documentation/guidance and pursue Option A later.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| `WithViews` registers open `IViewProjector<>` then applies four generic decorators | source inspection | decorator utility replaces the open registration with a factory | `src/read/CascadeEsdm.ReadModel/Composition/ReadModelBuilderExtensions.cs:17,25-28` |
| `AddGenericDecorator` uses `ServiceDescriptor.Describe(..., sp => ..., ...)` for matching registrations | source inspection | valid for closed registrations but invalid for an open generic service type | `src/shared/CascadeEsdm.SharedKernel/Composition/ServiceCollectionExtensions.cs:86-110` |
| Full-composition console repro using `WithViews` and one test view | repro | `System.ArgumentException: Open generic service type 'CascadeEsdm.ReadModel.Projecting.IViewProjector`1[TView]' requires registering an open generic implementation type.` | `/tmp/viewbuilder-repro` run on 2026-12-14 |
| Devin Review bug finding | review | host startup fails with standard view registration | PR #44, BUG_pr-review-job-10d7b25ede1b4fc4a7b5402f998f225a_0001 |

## Blast radius and rollback

- **What can break:** Option A changes existing read-model service registration shape/order; Option B leaves the standard host composition unusable and undermines the projection listener’s documented setup.
- **Who is affected:** consumers composing read-model views and the new projection listener.
- **Rollback plan:** Option A is a focused revert; Option B is a documentation/guidance-only revert.

## Recommendation and question

- **Recommended:** Option A, because it is the smallest repair to the pre-existing composition defect, does not redesign or extend decorators, and is necessary for the repo-standard fluent startup path required by MB-0006.
- **Question:** Do you approve Option A (authorize the localized closed-generic `WithViews` projector registration fix), or require Option B (preserve the boundary and remove `WithViews` reliance from MB-0006)?

## Follow-up

Raised after RR-MB-0006-01 fixed the first pre-existing startup failure and Devin Review/repro exposed the next pre-existing failure in the same standard composition path.
