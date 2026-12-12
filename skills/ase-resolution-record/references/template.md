---
id: RR-MB-0000-01
title: <short decision title>
status: draft            # draft | active | superseded
risk_tier: medium        # low | medium | high
triggered_by:            # CRP and/or MRP IDs
  - CRP-MB-0000-01
mission: MB-0000@<version>
decided_by: <name, role>
approved_by: <name, role> # required for medium/high
decided: <YYYY-MM-DD>
supersedes: none
superseded_by: none
---

# RR-MB-0000-01: <title>

## 1. Decision outcome [core]

- **Decision:** <one sentence>
- **Approved option:** <option from triggering pack, or accept / changes required / reject for an MRP>
- **Scope of approval:** <what this covers, and what it does not>

## 2. Rationale and trade-offs [core]

- **Why chosen:**
- **Key trade-offs accepted:**
- **Rejected and why:**

## 3. Constraints and follow-on rules [core]

- MUST:
- SHOULD:
- **Operational limits:**

## 4. Approvals and authority [core]

| Name | Role / authority | Risk tier | Timestamp |
|---|---|---|---|
| | | | |

## 5. Linked artifacts and evidence [core]

- **Triggering pack(s):** <!-- For an MRP include the reviewed implementation commit. -->
- **Evidence relied on:** <!-- pointers into the CRP/MRP evidence or manifest IDs -->
- **Tool outputs:**

## 6. Roll-back into the system [core]

| Target | Change | Status |
|---|---|---|
| Mentorship Pack (source) | none / <proposed edit to MP-<slug>#R-n or new rule> | proposed / applied (MP-<slug>@<v>) |
| Workflow Runbook (repo, `<workflowRunbookPath>/`) | none / <proposed gate, check, or trigger> | proposed / applied (WR-<slug>@<v>) |
| Workflow Runbook (mission delta) | none / <proposed edit to WR-MB-NNNN> | proposed / applied (WR-MB-NNNN@<v>) |
| Mission Brief (active / template) | none / <proposed edit> | proposed / applied (MB-0000@<v>) |

## 7. Supersession and history [extend]

<!-- For a replacement record the prior work, any remaining obligations and how CP queues were reconciled at activation. -->

- **Supersedes:**
- **Superseded by:**
- **Notes:**
