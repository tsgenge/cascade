---
id: WR-<slug>            # repo runbooks; mission runbooks use WR-MB-NNNN (id = filename stem)
title: <workflow name>
version: 1
status: draft            # draft | active | deprecated
owner: <human>
applies_to: <repos / paths / change classes>
mission: none            # mission runbooks only: MB-NNNN
parent: none             # mission runbooks only: WR-<slug>@<version> this deviates from
risk_tiers:              # observable touch-set/change-class definitions; highest match wins
  low: <definition>
  medium: <definition>
  high: <definition>       # include how uncertainty is escalated, never silently lowered
---

# WR-<slug>: <title>

<!-- Repo runbooks live at <workflowRunbookPath>/WR-<slug>.md and are canonical.
     Mission runbooks live at <missionsPath>/MB-NNNN/WR-MB-NNNN.md and are
     optional delta files: they list only deviations from `parent`, cite
     parent entries as WR-<slug>@<v>#S-n / #C-n / #T-n, and number their own
     new entries fresh. Omit sections with no mission-specific content. -->

## 0. Deviations from parent runbook [core]

<!-- Mission runbooks only. Repo runbooks omit this section. -->

| Parent ref | Change (override / add / remove) | Rationale |
|---|---|---|
| WR-<slug>@<v>#T-1 | | |

## 1. Entry gate [core]

- [ ] Mission Brief active (`status: active`) and current required challenge satisfied
- [ ] Repo runbook active at the brief's version, mission delta active with matching parent if present
- [ ] Active mission mentorship pack loaded and sources checked for version and status changes
- [ ] Governing RRs active, affected path free of pending decisions
- [ ] On resume, CP open and execution authority checked for each RR being applied
- [ ] Environment ready: <command>
- [ ] Baseline checks green: <command>

## 2. Stages and gates [core]

| Stage | Checkpoint | Gate type | Stop rule | Required outputs |
|---|---|---|---|---|
| S-1 Understand | | agentic / human / deterministic | | |
| S-2 Implement | | | | |
| S-3 Verify | | | | |
| S-4 Deliver | | | | Merge-Readiness Pack |

## 3. Deterministic checks [core]

<!-- Define the applicable stages and conditions here. Reference these checks from stage gates. -->

| ID | Check | Command | Required at stage |
|---|---|---|---|
| C-1 | Build | | |
| C-2 | Tests | | |
| C-3 | Lint / static analysis | | |
| C-4 | Security scan | | |

## 4. Exploration policy [extend]

- **Alternatives required:** <!-- e.g. ≥2 for changes above low risk -->
- **Comparison criteria:**
- **Decision rule:**

## 5. Decomposition and ownership protocol [extend]

- **How work is split:**
- **Ownership boundaries:**
- **Interface expectations:**
- **Handoff rules:** <!-- Continuity Pack required at every handoff -->

## 6. Escalation triggers [core]

| ID | Condition | Target role | Risk tier | Urgency |
|---|---|---|---|---|
| T-1 | Schema or data migration | | high | blocking |
| T-2 | Public API / backward compatibility change | | | |
| T-3 | Security-relevant change | | | |
| T-4 | New dependency | | | |
| T-5 | Divergence from conceptual plan needing approval | | | |

Routing metadata required on every Consultation Request Pack: `id`, `owner`, `target_role`, `risk_tier`, `urgency`, `status`, `trigger`, `mission`.

## 7. Required outputs [core]

| Output | When | Required fields |
|---|---|---|
| Continuity Pack | Every reset point | all [core] |
| Consultation Request Pack | On any T-n | all |
| Merge-Readiness Pack | S-4 | [core] + <extend sections required here> |
| Resolution Record | Each consult and merge decision | all [core] |

## 8. Layered readiness and integration scheduling [core]

Before review and at acceptance, apply the delivery gates in `ase-merge-readiness`. Each level requires the previous level. Use `incomplete` below code-complete. Specify any permitted AC deferral and required reviewer judgment.

| Level | `readiness` token | Definition (testable) |
|---|---|---|
| Code complete | `code-complete` | Implementation and required tests exist for the agreed scope. |
| Merge-ready | `merge-ready` | Applicable checks pass, ACs pass or have permitted deferrals, divergences approved, queues empty. |
| Integration-ready | `integration-ready` | |
| Right time to land | `right-time-to-land` | |

- **Sequencing / timing rules:**

## 9. Plan ledger and divergence rules [extend]

- The executed plan and divergence map are captured in the Merge-Readiness Pack.
- **Divergences requiring approval:** <!-- e.g. any change to scope, touched boundaries, or public interfaces -->

## 10. Commands and triggers [extend]

| Name | Kind | Fires when | Does | Accessible to | Wired in |
|---|---|---|---|---|---|
| | deterministic / partial / agentic | | | human-only / agent-only / both | CI / hook / skill / manual |

## 11. Traceability and explainability [extend]

- **What is logged when a gate or trigger runs:**
- **Where logs and traces live:**
- **How packs link to them:**

## Changelog

| Version | Date | Change | Source | Approved by |
|---|---|---|---|---|
| 1 | | Initial | | |
