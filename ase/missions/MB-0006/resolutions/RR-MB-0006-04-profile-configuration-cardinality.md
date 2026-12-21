---
id: RR-MB-0006-04
title: Require exactly one view-profile configuration per view
status: active
risk_tier: medium
triggered_by:
  - CRP-MB-0006-04
mission: MB-0006@4
decided_by: Tim Genge, Repo owner
approved_by: Tim Genge, Repo owner
decided: 2026-12-19
supersedes: none
superseded_by: none
---

# RR-MB-0006-04: Require exactly one view-profile configuration per view

## 1. Decision outcome [core]

- **Decision:** “CRP-MB-0006-04, option A, only one permitted. Rather than an exception on discovery, collation and an aggregate exception is preferred to reduce run-exception-run-exception loops during setup.”
- **Approved option:** CRP-MB-0006-04 Option A, modified so configuration cardinality validation is collated across the composed views and surfaced as one aggregate bootstrapping failure rather than throwing independently for the first invalid view discovered.
- **Scope of approval:** tighten the RR-MB-0006-03 configuration rule from “at least one” to exactly one concrete same-assembly `ViewProfileConfiguration<TView>` for every view added through `UsingProjection`/`AddView`, including views added indirectly through assembly scanning; collate all missing and duplicate configuration violations before throwing during bootstrapping; update tests, canonical docs, AI-context guidance, and merge-readiness evidence. This does not authorize decorator redesign, view-container composition redesign, replay implementation, distributed-locking implementation, telemetry redesign, public registration-contract expansion, or unrelated production changes.

## 2. Rationale and trade-offs [core]

- **Why chosen:** exactly one configuration per view gives an unambiguous projection-mapping contract and avoids duplicate or contradictory event mappings. Collating all configuration violations into one aggregate bootstrapping failure lets consumers fix all invalid views at once rather than iterating through repeated run-exception-run-exception setup cycles.
- **Key trade-offs accepted:** consumers that split one view's mappings across multiple configuration classes must merge them into one configuration type; composition must inspect all configured views before throwing; the bootstrapping exception shape changes from the current collated `InvalidOperationException` to an aggregate failure shape.
- **Rejected and why:** Option B was rejected because deterministic application of multiple configurations still leaves duplicate or contradictory mapping ownership ambiguous and does not implement the owner's exactly-one preference. Option C was rejected because explicit configuration selection expands the public composition API and adds bootstrapping noise when the desired contract is simply one configuration per view.

## 3. Constraints and follow-on rules [core]

- MUST:
  - Require exactly one concrete, non-abstract, closed `ViewProfileConfiguration<TView>` implementation in the same assembly as each configured view.
  - Treat zero configurations and multiple configurations as bootstrapping-validation violations for every view added through `AddView`, including views added indirectly through assembly scanning.
  - Validate all configured views before throwing; do not throw from per-view discovery and do not report only the first invalid view.
  - Throw one `AggregateException` at the composition validation boundary when any configuration-cardinality violations exist, with inner failures or messages that identify every offending view and, for duplicates, the duplicate configuration types.
  - Preserve deterministic configuration-type ordering by full name when reporting or applying configuration types.
  - Preserve the RR-MB-0006-03 requirements that configuration discovery remains same-assembly, the configuration contract remains internal, `RootViewProfile<TView>` remains empty-resolvable in shape, and invalid composition fails during bootstrapping rather than first projection use.
  - Register and apply the single discovered configuration for valid views; duplicate registrations must not be relied upon because composition fails before use.
  - Add regression coverage for zero, multiple, mixed missing/duplicate, duplicate-type reporting, deterministic collation across multiple views, and successful single-configuration composition.
  - Update canonical docs and AI-context text from “at least one” to exactly one and describe the aggregate bootstrapping failure behavior.
  - Re-run required validation and refresh MB-0006 merge-readiness evidence.
- SHOULD:
  - Keep the implementation localized to read-model composition/configuration, tests, docs/AI-context, and ASE artifacts.
  - Keep aggregate failure messages actionable by naming the required same-assembly exactly-one rule.
- **Operational limits:** this decision is limited to MB-0006 and PR #44. It tightens RR-MB-0006-03's cardinality rule but does not replace the rest of RR-MB-0006-03. Any view-container ownership redesign remains blocked on CRP-MB-0006-05 and a separate RR. Any additional pre-existing defect outside this exact configuration-cardinality correction path requires a new consult unless it is a routine correction necessary to prove this approved behavior.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | Repo owner; selected CRP-MB-0006-04 Option A with exactly-one cardinality and collated aggregate failure preference in direct session answer | medium | 2026-12-19T20:58 |
| Tim Genge | Repo owner review of this record before activation; direct answer “Approve RR-MB-0006-04 and RR-MB-0006-05: activate them but do not implement. I'll implement under a new agent.” | medium | 2026-12-21T08:53 |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** CRP-MB-0006-04.
- **Evidence relied on:** CRP-MB-0006-04 evidence bundle: owner review comment, source inspection of enumerable configuration injection and deterministic discovery, active RR-MB-0006-03 constraint, and focused composition verification.
- **Tool outputs:** PR #44 discussion r4934039331 and Devin reply comment 4988975797; current verification evidence referenced by CP-MB-0006.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none — mission-specific composition correction, not a reusable rule | none |
| Workflow Runbook (repo, `docs/runbooks/`) | none — no reusable gate or trigger change | none |
| Workflow Runbook (mission delta) | none — mission_runbook remains `none` | none |
| Mission Brief (active / template) | active MB-0006 updated to version 4 to include RR-MB-0006-04 in the bounded production-change exception and record the exactly-one collated aggregate configuration-validation constraint | applied (MB-0006@4) |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** created from the repo owner’s direct answer to CRP-MB-0006-04. This record tightens rather than supersedes RR-MB-0006-03: the same-assembly discovery, internal contract, and fail-fast bootstrapping requirements remain active, while “at least one” is tightened to exactly one. Activated by the repo owner’s direct answer “Approve RR-MB-0006-04 and RR-MB-0006-05: activate them but do not implement. I'll implement under a new agent.” on 2026-12-21T08:53. The mission brief was reconciled to version 4 as part of activation. No implementation was performed because the instruction limited this session to activation and stated implementation would occur under a new agent.
