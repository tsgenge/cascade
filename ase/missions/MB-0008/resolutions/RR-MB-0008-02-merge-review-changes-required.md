---
id: RR-MB-0008-02
title: Record MB-0008 merge review changes required
status: active
risk_tier: high
triggered_by:
  - MRP-MB-0008
mission: MB-0008@2
decided_by: Tim Genge, Repo owner
approved_by: Tim Genge, Repo owner
decided: 2026-12-23
supersedes: none
superseded_by: none
---

# RR-MB-0008-02: Record MB-0008 merge review changes required

## 1. Decision outcome [core]

- **Decision:** MRP-MB-0008 receives the review judgment `changes required — not merge-ready` for reviewed implementation commit `f86585d1c83fd5388f442b9067cba5866cfdcd76`.
- **Approved option:** `changes required`.
- **Scope of approval:** correct the five review findings by implementing the already-approved acceptance semantics and adding the missing regression coverage, then refresh the affected evidence and resubmit the MRP. The correction scope covers per-registration override isolation, Cosmos missing-item versus missing-infrastructure behavior, nullable open range boundaries, SQL decimal fidelity or an explicitly documented/tested precision contract, and reconciliation of AC-3 evidence against its written wording. It does not approve provider expansion, authorization work, cross-partition querying, persisted event/message format changes, or dependency expansion beyond the existing mission envelope.

## 2. Rationale and trade-offs [core]

- **Why chosen:** the review found that the build/package evidence was credible but the claim that all 16 acceptance properties passed was unsupported. Two high findings demonstrated behavior contrary to AC-5/AC-10/AC-11, two medium findings contradicted the approved range and decimal semantics, and AC-3 evidence contradicted the written acceptance property.
- **Key trade-offs accepted:** already-submitted implementation must be reworked and evidence regenerated before review can continue. Decimal fidelity is corrected by defining and enforcing a precise cross-provider supported contract rather than claiming unrestricted .NET decimal support.
- **Rejected and why:** accepting the pack unchanged would enshrine unsupported pass claims; rejecting the mission is unnecessary because each finding can be corrected within the approved MB-0008 scope.

## 3. Constraints and follow-on rules [core]

- MUST:
  - Isolate scope, notification-group, result-factory, and storage-model translator overrides per query registration, or reject conflicting registrations during composition.
  - Preserve Cosmos infrastructure failures as failures while allowing genuine missing items to remain absent single-query results.
  - Treat null range boundaries as open and omit a range predicate when both boundaries are null.
  - Define, document, enforce, and regression-test the supported decimal precision/range so equality, ranges, arrays, and ordering do not silently collapse distinct supported values.
  - Reconcile AC-3 implementation/evidence with the approved wording before resubmission.
  - Add focused unit coverage and real-provider regression coverage for the corrected semantics.
  - Refresh C-1/C-2/C-4 evidence before resubmission and preserve this review round in MRP history.
- MUST NOT:
  - Mark an affected acceptance row `pass` without fresh evidence.
  - Broaden scope beyond corrections required by the existing approved acceptance properties.
  - Suppress or misclassify provider infrastructure failures as ordinary misses.
- SHOULD:
  - Keep corrections narrow and avoid public API additions beyond those needed to make the approved AST/scope contract truthful.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | Repo owner; supplied the challenger review judgment and directed "Please add recommended tests and update behaviour to fix." | high | 2026-12-23T10:56Z |

## 5. Linked artifacts and evidence [core]

- **Triggering pack:** MRP-MB-0008, reviewed implementation commit `f86585d1c83fd5388f442b9067cba5866cfdcd76`.
- **Review findings:** per-registration override leakage; Cosmos infrastructure 404 masking; nullable range-boundary semantics; SQL decimal precision collapse; AC-3 evidence contradiction.
- **Review verification relied on:** fresh Release build, 214/214 ReadModel unit tests, three targeted failing repros, and existing C-2/C-4 evidence as reported in the review.
- **Execution direction:** direct owner instruction to add the recommended tests and update behavior to fix the findings.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none — mission-specific review correction | applied (no change) |
| Workflow Runbook (repo, `docs/runbooks/`) | none — existing merge-readiness process already covers this route | applied (no change) |
| Workflow Runbook (mission delta) | none — mission_runbook remains `none` | applied (no change) |
| Mission Brief (active / template) | none — corrections implement existing approved AC wording | applied (no change) |

## 7. Supersession and history [extend]

- **Supersedes:** none
- **Superseded by:** none
- **Notes:** this record captures the first review judgment only. Rework implementation evidence is recorded separately in CP-MB-0008 and the refreshed MRP before resubmission.
