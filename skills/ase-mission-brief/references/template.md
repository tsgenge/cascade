---
id: MB-0000
title: <short title>
version: 1
status: draft            # draft | approved | active | paused | done | superseded
owner: <accountable human>
approver: <approving human>
approved: <YYYY-MM-DD>
risk_tier: low           # low | medium | high (as defined in the Workflow Runbook)
mentorship: ase/missions/MB-0000/mentorship/MP-MB-0000.md   # focused pack the agent loads
mentorship_packs:        # source packs it was derived from (its `sources`)
  - MP-<slug>@<version>
runbook: WR-<slug>@<version>   # repo-wide runbook in docs/runbooks/
mission_runbook: none          # ase/missions/MB-0000/WR-MB-0000.md, only when the mission deviates
continuity_pack: ase/missions/MB-0000/continuity/CP-MB-0000.md   # or "inline" to use a Current State section
resolutions: []          # RR IDs that changed this brief
created: <YYYY-MM-DD>
---

# MB-0000: <title>

## 1. Goal and intent [core]

- **Objective:**
- **User value:**
- **Non-goals:**
- **Non-negotiable constraints:**

## 2. Conceptual plan [core]

<!-- Strategy and checkpoints. Not a step list. -->

- **Strategy:**
- **Checkpoints:**
  1.
- **Slow-mode triggers / decision boundaries:**

## 3. Success criteria [core]

- **In scope:**
- **Out of scope:**
- **Acceptance properties** (prefer properties and invariants over examples):
  - AC-1:
- **Preconditions:**
- **Postconditions:**
- **Budgets** (latency, cost, time, tokens):

## 4. Curated context [core]

<!-- Pointers, not pasted content. -->

- **Key files / modules:**
- **Architectural boundaries:**
- **Known gotchas:**
- **Mentorship Packs in scope:** <!-- mission pack path; source packs it draws on -->
- **Domains / change classes:** <!-- used with key files to select source packs -->
- **Mentorship rules relied on:** <!-- references such as MP-<slug>@<v>#R-n, not copies -->
- **Workflow Runbook entry point:** <!-- repo runbook ID@version; mission runbook path if any -->
- **Examples to follow:**
- **Data model notes:**
- **Resuming from:** <!-- Continuity Pack link, or n/a -->

## 5. Implementation guidance [extend]

- **Preferred patterns:**
- **Areas to avoid:**
- **Do-not-touch APIs:**
- **Compatibility constraints:**
- **Security constraints:**

## 6. Validation plan and evidence obligation [core]

| Acceptance property | Check method | Required evidence |
|---|---|---|
| AC-1 | | |

- **Required checks / test tiers:** <!-- reference runbook checks by ID -->

## 7. Autonomy envelope [core]

- **Allowed decisions:**
- **Must escalate** (decision → target role):
  - <decision> → <role>
- **Forbidden actions:**
- **Stop conditions:**
- **Consult triggers:** <!-- runbook trigger IDs plus mission-specific triggers -->
- **Acceptable risk thresholds:**

## 8. Version management [extend]

Clarifications land as deltas linked to a Resolution Record. This file is the rolled-up canonical brief.

| Version | Date | Change | Resolution Record |
|---|---|---|---|
| 1 | | Initial | — |

<!-- If continuity_pack is "inline", append:
## Current State
Use the sections of the Continuity Pack template, aggressively compacted. -->
