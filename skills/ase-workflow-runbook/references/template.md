---
id: WR-<slug>
title: <workflow name>
version: 1
status: draft            # draft | active | deprecated
owner: <human>
applies_to: <repos / paths / change classes>
mission: none            # mission runbooks only: MB-NNNN
parent: none             # mission runbooks only: WR-<slug>@<version> this deviates from
risk_tiers:              # definitions used by Mission Briefs and packs
  low: <definition>
  medium: <definition>
  high: <definition>
---

# WR-<slug>: <title>

<!-- Repo runbooks live at docs/runbooks/WR-<slug>.md and are canonical.
     Mission runbooks live at ase/missions/MB-NNNN/WR-MB-NNNN.md and are
     optional delta files: they list only deviations from `parent`, cite
     parent entries as WR-<slug>@<v>#S-n / #C-n / #T-n, and number their own
     new entries fresh. Omit sections with no mission-specific content. -->

## 0. Deviations from parent runbook [core]

<!-- Mission runbooks only. Repo runbooks omit this section. -->

| Parent ref | Change (override / add / remove) | Rationale |
|---|---|---|
| WR-<slug>@<v>#T-1 | | |

## 1. Entry gate [core]

- [ ] Mission Brief approved (`status: approved|active`)
- [ ] Mission mentorship pack loaded, and its `sources` versions match the current source packs (refresh if not)
- [ ] Resolution Records listed on the brief loaded
- [ ] Continuity Pack read (if resuming)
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

## 8. Layered readiness and integration scheduling [extend]

| Level | Definition (testable) |
|---|---|
| Code complete | |
| Merge-ready | |
| Integration-ready | |
| Right time to land | |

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
