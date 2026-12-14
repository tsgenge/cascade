---
id: RR-MB-0006-02
title: Replace WithViews with UsingProjection composition
status: active
risk_tier: medium
triggered_by:
  - CRP-MB-0006-02
mission: MB-0006@1
decided_by: Tim Genge, Repo owner
approved_by: Tim Genge, Repo owner
decided: 2026-12-14
supersedes: none
superseded_by: none
---

# RR-MB-0006-02: Replace WithViews with UsingProjection composition

## 1. Decision outcome [core]

- **Decision:** “Approve CRP-MB-0006-02 Option C: remove `WithViews` and implement `UsingProjection`”.
- **Approved option:** CRP-MB-0006-02 Option C.
- **Scope of approval:** remove the old `WithViews`/`ViewBuilder` read-model composition API; add a projection-focused `WithReadModel` → `UsingProjection` → `AddView` API; register closed per-view `IViewProjector<TView>`/`ViewProjector<TView>` services before applying the existing decorator chain; update projection-listener validation and public examples/docs, including the AI-context resource. This does not authorize decorator redesign, replay implementation, distributed-locking implementation, telemetry redesign, or unrelated existing production changes.

## 2. Rationale and trade-offs [core]

- **Why chosen:** `WithViews` is an older approach, has no known wild usage, and is currently nonfunctional in a standard host because its open-generic projector registration is replaced by an invalid open-generic factory when decorators are applied. Replacing it avoids investing in an obsolete API and gives the projection listener a coherent fluent bootstrap path.
- **Key trade-offs accepted:** the old public `WithViews`/`ViewBuilder` API is intentionally removed despite being a breaking source-level API change; documentation and examples must move together; the AI-context resource enters the approved touch set.
- **Rejected and why:** Option A was rejected because it repairs an API the repo owner wants to drop; Option B was rejected because manual projector registration is impractical and inconsistent with the required fluent bootstrapping.

## 3. Constraints and follow-on rules [core]

- MUST:
  - Remove `WithViews` and `ViewBuilder` rather than leaving a second obsolete composition path.
  - Add `UsingProjection` on `ReadModelBuilder` with a projection builder supporting at least `AddView<TView, TContainer>()` and the existing assembly-scanning capability carried forward.
  - Register `IViewProjector<TView>`/`ViewProjector<TView>` as closed scoped services for each configured view before applying the existing decorator chain.
  - Preserve the existing decorator ordering and decorator implementations; do not redesign replay, distributed locking, notification, or telemetry behavior in this mission.
  - Update projection-listener validation text and canonical docs/package docs/AI-context examples from `WithViews` to `UsingProjection`.
  - Add regression coverage proving first/repeated view registration and that a standard composition service provider can resolve the decorated closed `IViewProjector<TView>` pipeline.
  - Re-run required validation and refresh MB-0006 merge-readiness evidence.
- SHOULD:
  - Keep the new builder shape consistent with existing fluent composition naming and validation style.
  - Keep changes focused in read-model composition, read-model tests, docs/examples, and ASE artifacts.
- **Operational limits:** this decision is limited to MB-0006 and PR #44. Any additional pre-existing defect outside this exact replacement path requires a new consult unless it is a routine correction necessary to prove this approved behavior.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | Repo owner; selected Option C in session | medium | 2026-12-14T15:45 |
| Tim Genge | Repo owner review of this record before activation | medium | 2026-12-14T15:54 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** CRP-MB-0006-02.
- **Evidence relied on:** CRP-MB-0006-02 evidence bundle: source inspection, full-composition repro producing the open-generic service `ArgumentException`, repository search, Devin Review finding, and repo-owner statement that no known wild `WithViews` usage exists.
- **Tool outputs:** `/tmp/viewbuilder-repro` output; PR #44 review finding `BUG_pr-review-job-10d7b25ede1b4fc4a7b5402f998f225a_0001`.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none — mission-specific API replacement decision, not a reusable rule | none |
| Workflow Runbook (repo, `docs/runbooks/`) | none — no reusable gate or trigger change | none |
| Workflow Runbook (mission delta) | none — mission_runbook remains `none` | none |
| Mission Brief (active / template) | active MB-0006 updated to version 2 for the bounded composition exception, revised touch set, compatibility constraint, autonomy envelope, and decision history | applied |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** created from the decision-maker’s explicit revised-option approval and activated after decision-maker review. RR-MB-0006-01 remains historically valid; its narrowly authorized `ViewBuilder` initialization became unnecessary when `ViewBuilder` was removed under this approved replacement. Activation approval: Tim Genge, 2026-12-14, session answer, “Approve activation, update mission brief artifacts but do not commence the next session.” Execution direction: Tim Genge, 2026-12-14, fresh-session instruction, “Continue mission MB-0006.” Implementation and validation are complete at `202c3db69f4c3346bd521c93c6871c10a4eaa88e`; final merge-readiness judgment remains pending.
