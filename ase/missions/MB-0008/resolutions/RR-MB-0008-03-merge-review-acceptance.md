---
id: RR-MB-0008-03
title: Record MB-0008 merge review acceptance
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

# RR-MB-0008-03: Record MB-0008 merge review acceptance

## 1. Decision outcome [core]

- **Decision:** MRP-MB-0008 receives the review judgment `accept` for the resubmitted round, in the owner's words: "Approve the MRP for MB-0008, and complete the PR. All good."
- **Approved option:** `accept`.
- **Scope of approval:** final acceptance of the delivered read-model querying mission as evidenced in MRP-MB-0008, closure of the mission artifacts, and completion of PR #47 through the normal repository merge. The reviewed implementation commit is `be42168a43bc6a21fd4714bd55d3f9dab682fc1a`; the accepted PR head `5bf6cb10f6f1f71a69e8ddaab864ec67d563c3ff` adds only the zero-content rename `ProjectionPartitionLocator.cs` → `ProjectionScopeResolver.cs` and the owner-directed MP-cascade-core file-naming invariant, with PR validation green on that head. This approval does not extend to any further scope: no additional providers, dependency expansion, authorisation work, cross-partition querying, or persisted event/message format changes.

## 2. Rationale and trade-offs [core]

- **Why chosen:** the rework required by RR-MB-0008-02 was verified complete — all 16 acceptance properties carry fresh passing evidence, final C-1/C-2/C-4 gates are green locally, and independent PR CI passed on the reviewed head and again on the accepted head. The owner consciously accepted the deliberate residual review risks called out in the MRP: the POC public API removals, the additive Cosmos view payload correction, the new SQL Server package/dependency surface, the `Testcontainers.MsSql` package-name interpretation, the conservative decimal digit contract, and the execution-enriched AST design.
- **Key trade-offs accepted:** the POC query surface replacement is merged without external consumer compatibility, and rollback after merge requires owner direction because the replacement is broad.
- **Rejected and why:** `changes required` and `reject` are unnecessary because every finding from the first round was corrected within the approved envelope and no new finding remains open.

## 3. Constraints and follow-on rules [core]

- MUST:
  - Close MB-0008, CP-MB-0008, and MP-MB-0008 together with the acceptance reference before merge.
  - Push the closure commit to the delivery branch and confirm PR validation before merging PR #47.
  - Keep the closed mission artifacts frozen as the audit trail.
- MUST NOT:
  - Treat this acceptance as authority for scope beyond MB-0008@2.
  - Publish the locally packed `.nupkg` artifacts, which remain local ignored evidence.
- SHOULD:
  - Reuse the Cosmos emulator HTTPS-readiness probing pattern in future Testcontainers-based CI harnesses.

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| Tim Genge | Repo owner; supplied the explicit judgment "Approve the MRP for MB-0008, and complete the PR. All good." | high | 2026-12-23T16:05Z |

## 5. Linked artifacts and evidence [core]

- **Triggering pack:** MRP-MB-0008, reviewed implementation commit `be42168a43bc6a21fd4714bd55d3f9dab682fc1a`; accepted PR head `5bf6cb10f6f1f71a69e8ddaab864ec67d563c3ff`.
- **Evidence relied on:** MRP-MB-0008 scope-to-proof map (16/16 acceptance properties pass), final post-correction C-1/C-2/C-4 logs, PR CI run `51343393685` on the reviewed head and PR validation run `51362806551` green on the accepted head.
- **Prior round:** RR-MB-0008-02 recorded the first-round `changes required` judgment; its mandated corrections were verified complete before this acceptance.

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none — no reusable governance lesson beyond what MP-cascade-core already carries | applied (no change) |
| Workflow Runbook (repo, `docs/runbooks/`) | none — existing merge-readiness acceptance process already covers this route | applied (no change) |
| Workflow Runbook (mission delta) | none — mission_runbook remains `none` | applied (no change) |
| Mission Brief (active / template) | none — acceptance implements the existing approved brief; closure recorded in MB-0008 section 8 | applied (no change) |

## 7. Supersession and history [extend]

- **Supersedes:** none — RR-MB-0008-02 remains active as the record of the first review round; this record concerns the resubmitted round only.
- **Superseded by:** none
- **Notes:** acceptance activates no implementation work. The remaining consequences are closure bookkeeping and the configured post-closure merge, which the owner's instruction explicitly directs.
