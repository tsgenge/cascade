---
id: MB-0000
title: <short title>
version: 1
status: draft            # draft | approved | active | paused | done | superseded
owner: <accountable human>
approver: <approving human>
approved: <YYYY-MM-DD>
risk_tier: <low | medium | high>  # highest matching runbook/MP definition; never default to low
challenge_status: pending # not-required for low; pending | satisfied for medium/high
mentorship: <missionsPath>/MB-0000/mentorship/MP-MB-0000.md   # focused pack the agent loads
mentorship_packs:        # source packs it was derived from (its `sources`)
  - MP-<slug>@<version>
runbook: WR-<slug>@<version>   # repo-wide runbook under <workflowRunbookPath>/
mission_runbook: none          # <missionsPath>/MB-0000/WR-MB-0000.md, only when the mission deviates
continuity_pack: <missionsPath>/MB-0000/continuity/CP-MB-0000.md   # or "inline" to use a Current State section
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

### Risk basis and challenge analysis [core]

- **Risk-tier basis:** <!-- cite the highest matching runbook/MP definitions; do not default to low -->
<!-- Low: optional (`not-required`). Medium: required; another model is recommended. High: requires a different model or a human other than the change author. Ask: “What is the strongest reason this brief is wrong? Which assumption or alternative could invalidate it? What evidence would change the recommendation?” -->

| Version | Challenger | Model | Counterargument, assumptions and evidence checked | Disposition / residual risk |
|---|---|---|---|---|
| | | | | |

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

- **Touch set:** <!-- authoritative scope for pack selection and drift checks -->
  - Files / modules: <paths or globs the mission may affect>
  - Domains: <domain names>
  - Change classes: <kinds of change>
- **Key files / modules:** <!-- representative entry points inside the touch set -->
- **Architectural boundaries:**
- **Known gotchas:**
- **Mentorship Packs in scope:** <!-- mission pack path; source packs it draws on -->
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

## 8. Version management [core]

Record approved decisions with version and RR, editorial corrections with version and reason, and status events with actor and date at the current version. Include the delivery reference on acceptance.

| Version | Date | Change | Author | Model | Resolution Record |
|---|---|---|---|---|---|
| 1 | | Initial | | | — |

<!-- If continuity_pack is "inline", append:
## Current State
Put CP metadata in a fenced YAML block here, then use CP sections as subheadings. Keep brief and CP status and resolutions separate. -->
