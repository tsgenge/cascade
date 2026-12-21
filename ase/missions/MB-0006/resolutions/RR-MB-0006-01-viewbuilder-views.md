---
id: RR-MB-0006-01
title: Authorize minimal ViewBuilder initialization fix
status: active
risk_tier: medium
triggered_by:
  - CRP-MB-0006-01
mission: MB-0006@1
decided_by: Tim Genge, Repo owner
approved_by: Tim Genge, Repo owner
decided: 2026-12-14
supersedes: none
superseded_by: none
---

# RR-MB-0006-01: Authorize minimal ViewBuilder initialization fix

## 1. Decision outcome [core]

- **Decision:** “CRP-MB-0006-01 Option A: authorize the minimal pre-existing `ViewBuilder.Views` initialization fix”.
- **Approved option:** CRP-MB-0006-01 Option A.
- **Scope of approval:** initialize the pre-existing `ViewBuilder.Views` list and add focused regression coverage proving first/repeated view registration through the existing builder path. This does not authorize broader changes to existing production components, redesign of `WithViews`, decorator changes, or other out-of-scope MB-0006 work.

## 2. Rationale and trade-offs [core]

- **Why chosen:** the uninitialized list is an objective pre-existing defect that makes the repo-standard `WithViews` startup fail before the new projection listener can be composed; the minimal correction preserves the fluent composition approach required by MB-0006.
- **Key trade-offs accepted:** one existing production type changes behavior from throwing on first registration to performing the intended registration.
- **Rejected and why:** Option B was rejected because preserving the strict boundary would leave the standard startup broken and force projection-listener consumers into manual registration that diverges from repo conventions.

## 3. Constraints and follow-on rules [core]

- MUST:
  - Keep the production fix minimal: initialize `ViewBuilder.Views` only, plus directly necessary regression tests/evidence.
  - Re-run required validation after the fix and refresh MB-0006 merge-readiness evidence.
  - Make no other existing production component changes without a new explicit decision.
- SHOULD:
  - Prefer focused regression coverage close to the existing read-model composition tests.
- **Operational limits:** this decision is limited to MB-0006 and PR #44; it is not a standing waiver of the “no existing components changed” constraint.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | Repo owner; decision selected in session | medium | 2026-12-14T14:45 |
| Tim Genge | Repo owner; approved this record for activation and execution in session | medium | 2026-12-14T14:52 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** CRP-MB-0006-01.
- **Evidence relied on:** CRP-MB-0006-01 evidence bundle: source inspection, console repro resulting in `System.ArgumentNullException`, and Devin Review finding on PR #44.
- **Tool outputs:** `/tmp/viewbuilder-repro` repro output; PR #44 review finding `BUG_pr-review-job-7860ade1f2634c2386b4420085ee605d_0001`.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none — one-off mission exception, not a reusable rule | applied (no change) |
| Workflow Runbook (repo, `docs/runbooks/`) | none — no reusable gate or trigger change | applied (no change) |
| Workflow Runbook (mission delta) | none — mission_runbook remains `none` | applied (no change) |
| Mission Brief (active / template) | none — this active RR is the durable narrow exception to the existing-production boundary for MB-0006 only | applied (no change) |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** draft created from the decision-maker’s explicit CRP option selection. Tim Genge approved activation and execution with the exact selection: “Approve RR-MB-0006-01: activate it and implement the minimal ViewBuilder fix”.
