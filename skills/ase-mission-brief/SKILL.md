---
name: ase-mission-brief
description: Draft, refine, and approve a Mission Brief, the unit of delegation to an AI teammate. It covers goal and intent, conceptual plan, acceptance properties, curated context, autonomy envelope, and evidence obligation. Use when a human wants to start, scope, or delegate a task to an agent, asks for a mission, brief, or work order, or when a Mission Brief needs changing after a decision. This is the entry point for work under Agentic Software Engineering.
---

# Mission Brief

Template: [template.md](references/template.md). Save to `<missionsPath>/MB-NNNN/MB-NNNN-<slug>.md`. Allocate `NNNN` repo-wide: search `<missionsPath>/` for the highest existing `MB-` number and add one. Do not restart numbering inside a new mission folder. Alternatively, use the number provided by the human if they specify one.

## Repo options

On first invoke in a repo, read this skill's own `references/options.json` (the file beside this `SKILL.md`, wherever the skill is installed in the repo), then check the `references/options.json` of every other installed ASE skill that declares options (`ase-mentorship-pack`, `ase-workflow-runbook`, `ase-merge-readiness`, `ase-continuity-pack`, `ase-consultation-request`, `ase-resolution-record`). If any file is missing or any declared option is unset (`null`), invoke `ase-set-options` once to prompt the human and write all values before proceeding — mission-scoped skills (CRP, CP, MRP, RR) never prompt on their own. If `ase-set-options` is not installed locally, fetch it first: download `skills/ase-set-options/` from `https://github.com/tsgenge/ase` into this repo's `skills/` folder, then invoke it.

Once set, apply the options throughout:

- `commitAfterAseAction: true` — commit after each completed workflow step and each ASE action (draft saved, pack formed, approval recorded, stage gate passed), with a message naming the artifact. `false` — leave changes uncommitted unless the human asks.
- `mentorshipPackPath` — the directory holding source Mentorship Packs; replaces `docs/constitution` everywhere below.
- `workflowRunbookPath` — the directory holding repo Workflow Runbooks; replaces `docs/runbooks` everywhere below.
- `missionsPath` — the directory holding mission folders (`MB-NNNN/`); replaces `ase/missions` everywhere below. Default `ase/missions`.

## Roles

- The human authors and approves. The agent may draft.
- Execution starts only against a brief with `status: approved` or `active`.

## Drafting workflow

```
- [ ] 1. Collect intent
- [ ] 2. Load governing artifacts
- [ ] 3. Draft
- [ ] 4. Form the mission-specific mentorship pack
- [ ] 5. Completeness check
- [ ] 6. Human approval
```

1. **Collect intent.** Brainstorm with the human: objective, user value, non-goals, constraints, risks, candidate approaches. Ask at most 5 questions per round. Stop once every `[core]` section can be filled.
2. **Load governing artifacts.** Read the cross-cutting Mentorship Packs in `<mentorshipPackPath>` for owners and risk tiers, and the applicable Workflow Runbook(s) in `<workflowRunbookPath>/`. If no active repo runbook covers this work, create one first with `ase-workflow-runbook` ("Create a repo runbook") and get it activated before drafting sections 6 and 7. Record the runbook as `ID@version` in the frontmatter. Reference its checks and triggers from sections 6 and 7; do not copy them. Do not read every source pack; step 4 selects them.
3. **Draft.** Fill every `[core]` section. Fill `[extend]` sections only with content the human supplied. Write unknowns as `OPEN: <question>`. Never invent rules, owners, roles, or thresholds. If the mission needs gates, checks, triggers, or stage behavior the repo runbook does not provide, create a mission runbook `<missionsPath>/MB-NNNN/WR-MB-NNNN.md` with `ase-workflow-runbook` ("Create a mission runbook") and set `mission_runbook:` in the frontmatter. If the repo runbook covers everything, set `mission_runbook: none` and create no file.
4. **Form the mission mentorship pack.** Once section 4 names the touch set, use `ase-mentorship-pack` ("Form a mission pack") to write `<missionsPath>/MB-NNNN/mentorship/MP-MB-NNNN.md`. Set `mentorship:` to its path and list its `sources` under `mentorship_packs`. Cite mentorship rules from sections 5 and 7 by reference (`MP-<slug>@<v>#R-n`); do not copy them into the brief.
5. **Completeness check.**
   - Every acceptance property has an ID (`AC-n`), a check method, and the evidence it requires.
   - Every must-escalate item names a target role.
   - Non-goals are not empty.
   - Curated context holds pointers, not pasted content.
   - The conceptual plan has checkpoints and slow-mode triggers, not a step script.
   - No `OPEN:` items remain, unless the human explicitly accepts them.
   - The mission pack exists, every touch-set path was matched against source pack `applies_to`, and every excluded invariant has a reason.
   - `runbook:` names an active repo runbook at `ID@version`; `mission_runbook:` is either `none` or a WR-MB-NNNN file whose deviations are listed for approval.
6. **Approval.** Show the human a summary: objective, ACs, envelope, open items, and the mentorship selection (source packs included, invariants excluded, load-on-demand conditions). Approving the brief approves that selection; set the mission pack `status: active` with the brief. Do not set `status` from "looks good", "go", or "I'll accept or reject". The message must name this brief and say to approve it, and say separately if it should become `active`. If the artifact, the outcome, or any acceptance property is ambiguous, stop and ask. On an explicit approval, set `status: approved`, `approver`, and `approved` date.

## Changing an approved brief

- **Decision-bearing change** (for example, from a Consultation Request Pack): record a Resolution Record first. Then edit the brief, bump `version`, add a row to section 8, and append the RR ID to `resolutions`.
- **Non-decision edit** (typo, pointer fix): bump `version` and add a row to section 8.
- **Touch set change:** refresh the mission pack as well (`ase-mentorship-pack`, "Keep a mission pack current") and update `mentorship_packs`.
- Never change an approved brief silently during execution or review. Post-brief changes require a Resolution Record link in section 8; a version bump alone is not sufficient.

## Executing against a brief (agent)

1. Read the brief, its mission mentorship pack (`mentorship:`), its repo Workflow Runbook (`runbook:`) plus the mission runbook (`mission_runbook:`) if one exists, and the Continuity Pack if resuming. Load source Mentorship Packs only as the mission pack's Load on demand section directs.
2. Pass the runbook entry gate (repo runbook, then mission runbook if present).
3. Stay inside the autonomy envelope. Make allowed decisions yourself and note them in the Continuity Pack.
4. When you hit a must-escalate decision, a consult trigger, or a slow-mode trigger that requires a consult, use `ase-consultation-request`.
4b. **Ad-hoc decisions during execution or review.** Any decision made outside the autonomy envelope — including verbal decisions and PR/review comments that change code, approach, or constraints — MUST be captured before merge: raise a Consultation Request Pack (retrospective packs are allowed; see `ase-consultation-request`), get the human's explicit decision, record a Resolution Record, and bump the brief per "Changing an approved brief". A review comment that changes code IS a decision boundary even if the human does not frame it as a question.
5. At reset points, use `ase-continuity-pack`.
6. At delivery, use `ase-merge-readiness`.

## Closing a mission

When the Merge-Readiness Pack is accepted and the work is merged:

1. Set the brief's `status: done` (`draft | approved | active | paused | done | superseded`). Record the merge reference — PR URL or merge commit — in section 8 as a non-decision row; no version bump is needed for a status-only change.
2. Close the Continuity Pack per `ase-continuity-pack` (`status: closed`, merge reference in the snapshot).
3. Close the mission mentorship pack per `ase-mentorship-pack` (`status: closed` — it stays as the record of what governed the mission; do not refresh it).

Never clear or delete the brief, CP, or packs on completion — they are the audit trail and later missions may cite them.
