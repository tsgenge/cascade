---
name: ase-workflow-runbook
description: Author or extend a Workflow Runbook — the execution SOP for agent work, covering entry gates, stages, deterministic checks, escalation triggers, and required outputs. Use when defining how agent work must run in a repo, adding gates or consult triggers, wiring packs into CI or hooks, or when a Mission Brief needs behavior the repo runbook does not cover.
---

# Workflow Runbook

Two kinds of runbook:

| Kind | Template | Location | Authored by | Holds |
|---|---|---|---|---|
| Repo runbook | [template.md](references/template.md) | `<workflowRunbookPath>/WR-<slug>.md` (default `docs/runbooks/`) | Human (agent drafts and proposes) | Canonical stages, gates, checks, triggers |
| Mission runbook | [template.md](references/template.md) | `<missionsPath>/MB-NNNN/WR-MB-NNNN.md` | Agent, deviations only | Overrides, additions, and mission-specific gates; never restates the parent |

A mission needs a mission runbook only when it deviates from every applicable repo runbook. Otherwise the Mission Brief's `runbook:` field points at the repo runbook directly and no `WR-MB-NNNN` is created.

**Repo options.** On first invoke in a repo, read this skill's own `references/options.json`. If `workflowRunbookPath` or `missionsPath` is unset (`null`), invoke `ase-set-options` to prompt the human and write the values before proceeding; if `ase-set-options` is not installed locally, fetch `skills/ase-set-options/` from `https://github.com/tsgenge/ase` into this repo's `skills/` folder first. Use `workflowRunbookPath` wherever this skill says `docs/runbooks` (default `docs/runbooks`) and `missionsPath` wherever it says `ase/missions` (default `ase/missions`). Also read `commitAfterAseAction` from the same file: when `true`, commit each completed action (runbook drafted, activated, or updated) with a message naming the artifact; when `false` or unset, leave changes uncommitted.

## Roles

- Humans author and approve repo runbooks.
- Agents may propose changes. Proposals follow the Mentorship Pack update format, targeting a runbook section.
- Agents draft mission runbooks; a mission runbook is approved together with its Mission Brief.

## Create a repo runbook

1. **Inventory existing automation:** CI workflows, build/test/lint scripts, package scripts, git hooks, harness hooks and commands, branch protection, required reviewers.
2. **Draft** the `[core]` sections from that inventory. Every deterministic check must be a runnable command.
3. **Classify** each gate as `deterministic`, `human`, or `agentic`.
4. **Assign IDs.** Give stages IDs `S-n`, checks `C-n`, and escalation triggers `T-n`. Mission Briefs and packs cite these IDs.
5. **Pull in essential invariants.** Every Mentorship Pack `[invariant]` marked `none: propose WR gate` gets a gate, or an explicit "not enforced" decision.
6. **Human review.** Do not set `status: active` until the human names this runbook and tells you to activate it. If the message could be a comment, a content edit, or an approval, ask which. Then set `status: active`.

## Create a mission runbook

Create `WR-MB-NNNN` only when the mission needs gates, checks, triggers, or stage changes the applicable repo runbook(s) do not provide. It is a delta file:

1. **Set `id: WR-MB-NNNN`** — the ID embeds the mission number and matches the filename `WR-MB-NNNN.md`. Then set `parent:` to the repo runbook `ID@version` it deviates from, and `mission:` to the MB ID.
2. **List deviations only.** For each change, cite the parent entry it overrides or extends (`WR-<slug>@<v>#S-n`, `#C-n`, `#T-n`). Never copy parent content into the mission runbook.
3. **Number new entries fresh** within the mission runbook (`S-1`, `C-1`, `T-1`, ...). Citations include the WR slug (`WR-MB-NNNN T-1`), so they cannot collide with parent IDs.
4. **Fill only the sections that deviate.** Omit sections with no mission-specific content.
5. **Approve with the brief.** Show the deviations in the brief approval summary. Activate the mission runbook on approval. At entry and resume require an active delta whose `parent` matches the brief's active repo runbook version. Stop on a mismatch and obtain approval for reconciled deviations before applying them.

## Rules

- Define risk tiers by observable touch sets, change classes and consequences. The highest matching definition wins; provide an uncertainty rule that asks the human rather than defaulting to low.
- Every escalation trigger has a condition, target role, risk tier, and urgency.
- Every stage lists its required outputs (which packs, and which fields must be filled).
- Define baseline readiness in section 8, including testable code-complete and merge-ready conditions. Higher levels build on earlier ones. Identify any reviewer condition separately from technical requirements. State whether an active RR can defer a partial or unverified AC. Use `incomplete` below code-complete.
- Section 3 owns each deterministic check's command, stages and applicability. Reference that table from gates and briefs. Resolve conflicting definitions before continuing.
- Where the harness or CI supports it, wire deterministic gates into hooks or CI rather than relying on the agent reading the runbook. Record where each gate is wired under Commands and triggers.
- Packs produced because a trigger fired cite the trigger ID.
- **Ad-hoc change capture:** Apply `ase-consultation-request` to changes in agreed behavior, scope, approach, constraints or public surface and any trigger. Require the active RR linked in brief section 8 before implementation, or reconcile retrospective work before continuing. Track routine corrections to existing ACs in Continuity and verification evidence. Where possible, check for a matching active RR on scope drift in CI.
- A mission runbook never overrides a parent gate silently: each override names the parent entry and the reason.
- When a mission runbook gate proves reusable, propose promoting it into the repo runbook through a Resolution Record's roll-back section at merge-readiness. Do not edit the repo runbook during the mission.

## Applying a runbook (agent)

1. Pass the entry gate before execution and on resume. Check active governing versions including any mission delta's parent. Apply its entry gate on top of the repo gate. If a gate fails, stop and report.
2. Work stage by stage. A gate either passes with evidence or stops work. Where a mission runbook overrides a parent stage, check, or trigger, the mission version governs for this mission only.
3. Follow the exploration policy before committing to an approach.
4. When a `T-n` condition is met, use `ase-consultation-request` and cite the full trigger ID (`WR-<slug> T-n` or `WR-MB-NNNN T-n`).
5. Produce the required outputs for each stage.
