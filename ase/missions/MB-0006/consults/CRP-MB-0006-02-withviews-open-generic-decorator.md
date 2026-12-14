---
id: CRP-MB-0006-02
title: Replace broken WithViews composition with UsingProjection
status: resolved
owner: Devin
target_role: Repo owner
risk_tier: medium
urgency: blocking
trigger: MB-0006 constraints — existing production changes outside RR-MB-0006-01 require explicit authorization; Devin Review BUG_pr-review-job-10d7b25ede1b4fc4a7b5402f998f225a_0001; repo-owner direction of 2026-12-14
mission: MB-0006@1
continuity_pack: ase/missions/MB-0006/continuity/CP-MB-0006.md
resolution: RR-MB-0006-02
created: 2026-12-14
---

# CRP-MB-0006-02: Replace broken WithViews composition with UsingProjection

## Decision statement

Should MB-0006 repair the pre-existing `WithViews` composition path, avoid it, or remove/replace it with the repo-owner-proposed `WithReadModel` → `UsingProjection` → `AddView` composition API?

## Minimal context

- **Relevant brief excerpts:** MB-0006 requires fluent bootstrapping consistent with the repo approach and originally forbade existing production changes. RR-MB-0006-01 authorized only initialization of `ViewBuilder.Views`; it explicitly did not authorize broader changes to existing production components.
- **Constraints:** no further existing production implementation/behavior change without explicit authorization; no decorator redesign, replay implementation, distributed-locking implementation, or telemetry redesign in this mission.
- **Repo-owner constraint clarification:** “Its worth noting we know no one is using WithViews in the wild, so we can drop concerns around API change.”
- **Impacted modules:** `src/read/CascadeEsdm.ReadModel/Composition/ReadModelBuilderExtensions.cs`, `ViewBuilder.cs` or its replacement, projection-listener documentation/validation guidance, canonical docs, package READMEs, and the AI-context resource if the public composition example changes.

## Options and trade-offs

### Option A: Authorize a localized closed-generic `WithViews` projector registration fix

- **What:** in `WithViews`, register `IViewProjector<TView>`/`ViewProjector<TView>` closed for each view discovered by `ViewBuilder`, then apply the existing decorator chain to those closed registrations. Do not redesign decorators or change replay/locking/telemetry behavior.
- **Pros:** smallest repair to the existing API; keeps per-view projector lifetimes and existing decorator ordering intent; limited to one existing composition file plus focused tests.
- **Cons:** retains an API the repo owner now identifies as an older approach; another explicit exception to the original no-existing-production-change boundary; changes registration shape/order in an existing production type.
- **Risk / cost / timeline:** medium-low implementation risk; small focused change. Consumers currently cannot build this composition successfully.
- **Blast radius:** all consumers of `WithViews`, though the repo owner states there is no known wild usage.
- **Rollback:** revert the focused commit restoring the prior open-generic registration order.

### Option B: Preserve the boundary and remove `WithViews` reliance from MB-0006 documentation/guidance

- **What:** make no further existing-production change; revise projection-listener documentation and validation messages so they no longer present `WithViews` as the standard setup, and require consumers to register projectors manually.
- **Pros:** avoids further changes to existing production behavior.
- **Cons:** leaves the old read-model startup broken; manual projector registration is impractical because the built-in projector/decorator pipeline is internal and centralized in composition; the feature becomes inconsistent with the fluent bootstrapping required by the mission.
- **Risk / cost / timeline:** high adoption risk; small documentation cost but significant consumer integration cost and likely follow-up rework.
- **Blast radius:** MB-0006 documentation and consumer-facing guidance; existing broken `WithViews` behavior remains unchanged.
- **Rollback:** restore the current documentation/guidance and pursue another option later.

### Option C: Remove `WithViews` and replace it with `UsingProjection` — repo-owner proposed

- **What:** remove the old `WithViews`/`ViewBuilder` composition API and add a projection-focused fluent API shaped as:
  ```csharp
  cascade.WithReadModel(read => read
      .UsingProjection(projection => projection
          .AddView<OrderView, ViewsContainer>())
      .AddProjectionListener(listener => listener
          .WithTopic("events")
          .AddView<OrderView>()))
  ```
  The new projection builder carries forward view registration and assembly-scanning capability, registers closed `IViewProjector<TView>`/`ViewProjector<TView>` services per view before applying the existing decorator chain, and preserves existing decorator logic without redesign. Update projection-listener validation/docs and public composition examples, including the AI-context resource, to the replacement API.
- **Pros:** directly follows the repo-owner’s desired bootstrap direction; removes the old broken API instead of repairing then immediately replacing it; unblocks a coherent projection-listener bootstrap story; closed registration avoids the Microsoft DI open-generic factory failure; no known wild usage means API-removal compatibility concern is intentionally accepted.
- **Cons:** broader public API and documentation change than Option A; removes `WithViews` rather than merely repairing it; requires careful migration of existing tests/docs and explicit acceptance that the AI-context resource enters scope.
- **Risk / cost / timeline:** medium implementation risk because composition registration order and decorator wrapping must be verified end-to-end; still a focused change in composition/tests/docs. No known production consumers means rollout risk is low despite the API removal.
- **Blast radius:** read-model composition public API, projection listener docs/validation, canonical docs/package docs/AI-context examples, and any internal tests using `WithViews`/`ViewBuilder`. No known wild consumers.
- **Rollback:** revert the focused replacement commit; the old API was already nonfunctional in a standard host, so rollback primarily restores source compatibility rather than working runtime behavior.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| `WithViews` registers open `IViewProjector<>` then applies four generic decorators | source inspection | decorator utility replaces the open registration with a factory | `src/read/CascadeEsdm.ReadModel/Composition/ReadModelBuilderExtensions.cs:17,25-28` |
| `AddGenericDecorator` uses `ServiceDescriptor.Describe(..., sp => ..., ...)` for matching registrations | source inspection | valid for closed registrations but invalid for an open generic service type | `src/shared/CascadeEsdm.SharedKernel/Composition/ServiceCollectionExtensions.cs:86-110` |
| Full-composition console repro using `WithViews` and one test view | repro | `System.ArgumentException: Open generic service type 'CascadeEsdm.ReadModel.Projecting.IViewProjector`1[TView]' requires registering an open generic implementation type.` | `/tmp/viewbuilder-repro` run on 2026-12-14 |
| Devin Review bug finding | review | host startup fails with standard view registration | PR #44, BUG_pr-review-job-10d7b25ede1b4fc4a7b5402f998f225a_0001 |
| Repository search | source inspection | no working in-repo consumer depends on `WithViews`; references are docs/examples plus the newly added regression coverage | `grep -R "WithViews"` across `src/`, `tests/`, `docs/` |
| Repo-owner usage knowledge | human evidence | “we know no one is using WithViews in the wild” | Tim Genge, 2026-12-14, session message |

## Blast radius and rollback

- **What can break:** Option A changes existing read-model service registration shape/order; Option B leaves the standard host composition unusable; Option C intentionally removes the old public composition API and replaces docs/examples while preserving decorator behavior.
- **Who is affected:** consumers composing read-model views and the new projection listener; the repo owner states there are no known wild `WithViews` consumers.
- **Rollback plan:** Options A/C are focused code reverts; Option B is a documentation/guidance-only revert.

## Recommendation and question

- **Recommended:** Option C, because it is the repo owner’s stated direction, removes the obsolete broken API instead of investing in it, avoids the open-generic failure through closed per-view registration, and has low rollout concern given the stated lack of wild usage.
- **Question:** Do you approve Option C (remove `WithViews` and implement the `WithReadModel` → `UsingProjection` → `AddView` replacement as described), or require Option A/B instead?

## Follow-up

Raised after RR-MB-0006-01 fixed the first pre-existing startup failure and Devin Review/repro exposed the next pre-existing failure in the same standard composition path.

- **Tim Genge, Repo owner, 2026-12-14, session answer:** “Add another option (C) remove WithViews approach and replace with a WithReadModel -> UsingProjection -> AddView. WithView was an older approach I think for now we can actually drop. Sorry! This will unblock the bootstrap approach for the Projection listener. Add and I'll approve.”
- **Tim Genge, Repo owner, 2026-12-14, session message:** “Its worth noting we know no one is using WithViews in the wild, so we can drop concerns around API change.”
- **Agent response:** Option C added above with the closed-registration implementation constraint, no decorator redesign, documentation/AI-context scope explicitly included, and API-removal compatibility concern marked as accepted due to no known wild usage.
- **Tim Genge, Repo owner, 2026-12-14, session answer:** “Approve CRP-MB-0006-02 Option C: remove `WithViews` and implement `UsingProjection`”. Draft resolution record pending as RR-MB-0006-02.
- **Tim Genge, Repo owner, 2026-12-14, session answer:** “Approve activation, update mission brief artifacts but do not commence the next session.” RR-MB-0006-02 activated; implementation remains held until explicit execution direction.
