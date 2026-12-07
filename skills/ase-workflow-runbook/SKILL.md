---
name: ase-workflow-runbook
description: Author or extend a Workflow Runbook (Agentic Software Engineering, Ahmed E. Hassan), the execution SOP for agent work. It covers the entry gate, stages and gates, deterministic checks, exploration policy, ownership, escalation triggers, required outputs, layered readiness, plan ledger rules, commands and triggers, and traceability. Use when defining how agent work must be executed in a repo, adding gates or consult triggers, or wiring packs into CI, hooks, or commands. It is generated per mission.
---

# Workflow Runbook

Template: [template.md](template.md). Use one file per mission, at `ase/missions/MB-NNNN/WR-MB-NNNN.md`, overwritten in place (git keeps the history). The number matches the mission.

## Roles

- Humans author and approve.
- Agents may propose changes. Proposals follow the Mentorship Pack update format, targeting a runbook section.

## Create workflow

1. **Inventory existing automation:** CI workflows, build/test/lint scripts, package scripts, git hooks, harness hooks and commands, branch protection, required reviewers.
2. **Draft** the `[core]` sections from that inventory. Every deterministic check must be a runnable command.
3. **Classify** each gate as `deterministic`, `human`, or `agentic`.
4. **Assign IDs.** Give stages IDs `S-n`, checks `C-n`, and escalation triggers `T-n`. Mission Briefs and packs cite these IDs.
5. **Pull in essential invariants.** Every Mentorship Pack `[invariant]` marked `none: propose WR gate` gets a gate, or an explicit "not enforced" decision.
6. **Human review.** Do not set `status: active` until the human names this runbook and tells you to activate it. If the message could be a comment, a content edit, or an approval, ask which. Then set `status: active`.

## Rules

- Every escalation trigger has a condition, target role, risk tier, and urgency.
- Every stage lists its required outputs (which packs, and which fields must be filled).
- Readiness levels are defined in testable terms.
- Where the harness or CI supports it, wire deterministic gates into hooks or CI rather than relying on the agent reading the runbook. Record where each gate is wired under Commands and triggers.
- Packs produced because a trigger fired cite the trigger ID.

## Applying a runbook (agent)

1. Pass the entry gate before any change. If it fails, stop and report.
2. Work stage by stage. A gate either passes with evidence or stops work.
3. Follow the exploration policy before committing to an approach.
4. When a `T-n` condition is met, use `ase-consultation-request` and cite `T-n`.
5. Produce the required outputs for each stage.
