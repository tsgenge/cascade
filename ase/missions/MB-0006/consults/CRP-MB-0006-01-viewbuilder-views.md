---
id: CRP-MB-0006-01
title: Pre-existing ViewBuilder startup failure blocks documented WithViews flow
status: resolved
owner: Devin
target_role: Repo owner
risk_tier: medium
urgency: blocking
trigger: MB-0006 constraints — existing production types and behavior must not be modified; Devin Review BUG_pr-review-job-7860ade1f2634c2386b4420085ee605d_0001
mission: MB-0006@1
continuity_pack: ase/missions/MB-0006/continuity/CP-MB-0006.md
resolution: RR-MB-0006-01
created: 2026-12-14
---

# CRP-MB-0006-01: Pre-existing ViewBuilder startup failure blocks documented WithViews flow

## Decision statement

May MB-0006 make a minimal fix to the pre-existing uninitialized `ViewBuilder.Views` list so the documented standard `WithViews` startup works, or must the mission preserve the strict no-existing-production-change boundary and remove reliance on `WithViews`?

## Minimal context

- **Relevant brief excerpts:** MB-0006 states: “No existing components should be changed” and interprets that as “existing production types and behavior must not be modified.” It also requires fluent bootstrapping consistent with the existing repo approach.
- **Constraints:** no existing production component implementation/behavior change without explicit authorization; no expansion beyond the approved touch set; medium-risk delivery.
- **Impacted modules:** `src/read/CascadeEsdm.ReadModel/Composition/ViewBuilder.cs`, projection-listener documentation and validation guidance, standard consumer startup composition.

## Options and trade-offs

### Option A: Authorize the one-line pre-existing `ViewBuilder` fix

- **What:** initialize `ViewBuilder.Views` as an empty list and add focused regression coverage proving first and repeated view registration through the existing builder.
- **Pros:** the documented standard `WithViews` flow works; `IViewProjector<>` registrations, decorators, AutoMapper profiles, and view-store registrations remain centralized in the existing composition path; the projection listener is usable as documented.
- **Cons:** deliberately changes an existing production type and therefore requires explicit relaxation of the mission boundary.
- **Risk / cost / timeline:** low implementation risk; minutes to implement and test; behavioral change is from immediate startup failure to intended operation.
- **Blast radius:** all consumers of `WithViews`; currently they cannot successfully register a first view, so no working consumer behavior is expected to depend on the failure.
- **Rollback:** revert the focused commit restoring the uninitialized property.

### Option B: Preserve the strict boundary and remove `WithViews` reliance from MB-0006 documentation/guidance

- **What:** keep `ViewBuilder` unchanged; revise projection-listener docs and validation messages so they no longer present `WithViews` as the standard setup, and document/manual-register projector requirements instead.
- **Pros:** fully preserves the approved no-existing-production-change boundary; no behavior change in existing production types.
- **Cons:** leaves the pre-existing startup bug in place; diverges from the repo’s fluent bootstrapping convention; consumers lose the centralized `WithViews` projector/decorator/AutoMapper registration path and must reproduce it manually or cannot realistically use the listener.
- **Risk / cost / timeline:** medium adoption risk; small documentation/test cost, minutes; higher long-term integration cost for consumers.
- **Blast radius:** only MB-0006 documentation and new projection-listener validation guidance; existing broken `WithViews` behavior remains unchanged.
- **Rollback:** restore the current documentation/guidance and pursue Option A later.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| `ViewBuilder.Views` is declared but never initialized before `Views.All(...)` / `Views.Add(...)` | source inspection | first view registration dereferences null | `src/read/CascadeEsdm.ReadModel/Composition/ViewBuilder.cs:18,38,42` |
| Console repro constructing `ViewBuilder` and calling `AddView<TestView, TestContainer>()` | repro | `System.ArgumentNullException: Value cannot be null. (Parameter 'source')` | `/tmp/viewbuilder-repro` run on 2026-12-14 |
| Devin Review bug finding | review | documented standard setup fails before `AddProjectionListener` runs | PR #44, BUG_pr-review-job-7860ade1f2634c2386b4420085ee605d_0001 |
| No existing test/source usage in this repo successfully exercises `WithViews` view registration | repository search | no passing precedent found | `grep -R "WithViews"` across `src/` and `tests/` |

## Blast radius and rollback

- **What can break:** Option A alters existing `WithViews` startup behavior; Option B makes projection listener adoption awkward and leaves the standard read-model bootstrap broken.
- **Who is affected:** consumers composing read-model views and the new projection listener.
- **Rollback plan:** Option A is a focused revert; Option B is a documentation/guidance-only revert.

## Recommendation and question

- **Recommended:** Option A, because it is a minimal correction to an objectively uninitialized existing property and is necessary for the repo-standard fluent composition path that MB-0006 is explicitly meant to follow.
- **Question:** Do you approve Option A (authorize the minimal `ViewBuilder.Views` initialization fix), or require Option B (preserve the strict boundary and remove `WithViews` reliance from MB-0006)?

## Follow-up

Raised after Devin Review on PR #44 identified that the documented standard startup fails before `AddProjectionListener` runs.

- **Tim Genge, Repo owner, 2026-12-14, session answer:** “CRP-MB-0006-01 Option A: authorize the minimal pre-existing `ViewBuilder.Views` initialization fix”. RR-MB-0006-01 was approved and activated on 2026-12-14.
