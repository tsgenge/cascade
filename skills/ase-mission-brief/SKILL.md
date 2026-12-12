---
name: ase-mission-brief
description: Draft, refine, and approve a Mission Brief, the unit of delegation to an AI teammate. It covers goal and intent, conceptual plan, acceptance properties, curated context, autonomy envelope, and evidence obligation. Use when a human wants to start, scope, or delegate a task to an agent, asks for a mission, brief, or work order, or when a Mission Brief needs changing after a decision. This is the entry point for work under Agentic Software Engineering.
---

# Mission Brief

Template: [template.md](references/template.md). Save to `<missionsPath>/MB-NNNN/MB-NNNN-<slug>.md`. Allocate `NNNN` repo-wide: search `<missionsPath>/` for the highest existing `MB-` number and add one. Do not restart numbering inside a new mission folder. Alternatively, use the number provided by the human if they specify one.

## Repo options

On first invoke in a repo, read this skill's own `references/options.json` (the file beside this `SKILL.md`, wherever the skill is installed in the repo), then check the `references/options.json` of every other installed ASE skill that declares options (`ase-mentorship-pack`, `ase-workflow-runbook`, `ase-merge-readiness`, `ase-continuity-pack`, `ase-consultation-request`, `ase-resolution-record`). If any file is missing or any declared option is unset (`null`), invoke `ase-set-options` once to prompt the human and write all values before proceeding — mission-scoped skills (CRP, CP, MRP, RR) never prompt on their own. If `ase-set-options` is not installed locally, fetch it first: download `skills/ase-set-options/` from `https://github.com/tsgenge/ase` into this repo's `skills/` folder, then invoke it.

Once set, apply the options throughout:

- `commitAfterAseAction: true` — commit after each completed workflow step and each ASE action (draft saved, pack formed, approval recorded, stage gate passed), with a message naming the artifact. `false` or unset (`null`) — leave changes uncommitted unless the human asks. Every ASE skill reads this option from its own `references/options.json`; `ase-set-options` keeps the values in sync.
- `mentorshipPackPath` — the directory holding source Mentorship Packs; replaces `docs/constitution` everywhere below.
- `workflowRunbookPath` — the directory holding repo Workflow Runbooks; replaces `docs/runbooks` everywhere below.
- `missionsPath` — the directory holding mission folders (`MB-NNNN/`); replaces `ase/missions` everywhere below. Default `ase/missions`.

## Roles

- The human authors and approves. The agent may draft.
- `approved` means cleared to execute but held — work has not started. `active` means the human has ordered execution and work is in flight.
- Execution starts only against a brief with `status: active`.

## Status lifecycle

`draft` → `approved` (explicit human approval) → `active` (explicit execute order) → `done` (final MRP acceptance). An approve-and-execute instruction may cover both transitions. A hold order moves `active` to `paused`. An explicit resume order returns it to `active` subject to entry gates and per-RR authority. Record each event in section 8.

On explicit owner supersession, hold execution and identify the successor. Obtain a disposition for each pending item (withdraw or resolve consults, verify completed work, document cancelled or transferred work with successor links). Preserve history and require fresh authority in the successor. Once queues are reconciled and empty, mark the brief `superseded`, close its CP and mission mentorship pack, and record the successor in section 8. Treat `done` and `superseded` as terminal.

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
4. **Form the mission mentorship pack.** Once section 4's Touch set field is filled, use `ase-mentorship-pack` ("Form a mission pack") to write `<missionsPath>/MB-NNNN/mentorship/MP-MB-NNNN.md`. Set `mentorship:` to its path and list its `sources` under `mentorship_packs`. Cite mentorship rules from sections 5 and 7 by reference (`MP-<slug>@<v>#R-n`); do not copy them into the brief.
5. **Completeness check.**
   - Every acceptance property has an ID (`AC-n`), a check method, and the evidence it requires.
   - Every must-escalate item names a target role.
   - Non-goals are not empty.
   - Curated context holds pointers, not pasted content.
   - The conceptual plan has checkpoints and slow-mode triggers, not a step script.
   - No `OPEN:` items remain, unless the human explicitly accepts them.
   - The mission pack exists, the Touch set field names the files/modules, domains, and change classes used for selection, every touch-set path was matched against source pack `applies_to`, and every excluded invariant has a reason.
   - `runbook:` names an active repo runbook at `ID@version`; `mission_runbook:` is either `none` or a WR-MB-NNNN file whose deviations are listed for approval.
6. **Approval.** Show the objective, ACs, envelope, open items, mentorship selection (included sources, excluded invariants, load-on-demand conditions) and any mission runbook deviations. Require explicit approval naming this brief. For “looks good”, “go”, or ambiguous ACs, ask before changing status. Record `approver` and `approved` date, set the brief to `approved` and activate the mission pack and any approved mission runbook. Record the approval in section 8. Wait for an explicit execution order unless given together.

## Changing an approved brief

- **Decision** changing the agreed brief or governing approach: obtain an active RR first. Apply the approved delta, bump `version`, link the RR in section 8 and append it to `resolutions`.
- **Editorial correction** (typo or pointer only): bump `version` and record the reason in section 8 without an RR.
- **Status event**: add a dated row at the current version with actor and reason. Include the review RR on acceptance.
- **Inline continuity**: maintain only the CP block and its own metadata. Routine CP updates need no brief version or section 8 row.
- On a Touch set change refresh the mission pack and update `mentorship_packs`. Sync CP `mission_version` after brief revisions. Add section 8 to older briefs on first update.

## Executing against a brief (agent)

**Activation.** When the human orders execution of an `approved` brief, set `status: active` and add a non-decision row to section 8 (`Execution started`) before starting work. Do not start work while the brief is still `approved`.

1. Read the brief, mission mentorship pack, repo runbook and any mission runbook. On resume follow `ase-continuity-pack` before acting. A pending RR requires explicit authority for that decision even when the mission is active.
2. Pass the runbook entry gate (repo runbook, then mission runbook if present).
3. Stay inside the autonomy envelope. Check escalation triggers first. Make remaining allowed decisions yourself and note them in the Continuity Pack.
4. When you hit a must-escalate decision, a consult trigger, or a slow-mode trigger that requires a consult, use `ase-consultation-request`.
5. **Human feedback during execution or review.** Apply the classification in `ase-consultation-request` to chat, calls, comments and edits. Record routine corrections against existing ACs in Continuity and refresh evidence. Stop and consult on changes to agreed behavior, scope, approach, constraints or public surface, envelope breaches and triggers. Confirm even retrospective decisions against a named CRP. Link the active RR in section 8 for decision-bearing changes before proceeding.
6. At reset points, use `ase-continuity-pack`.
7. At delivery, use `ase-merge-readiness`.

## Closing a mission

Close only through the final acceptance gate in `ase-merge-readiness`. Verify the active acceptance RR, satisfied delivery gates and empty CP queues together before writing any terminal status. One branch may carry several missions.

1. Set the brief to `done` and record the acceptance RR and delivery reference (PR URL or branch and reviewed commit) in section 8 at the current version.
2. Close the CP with the same reference and RR in the snapshot. Create the CP if needed, respecting inline storage.
3. Set the mission mentorship pack to `closed` and freeze the versions that governed the work. Later governance edits apply to other active missions.

Never clear or delete the brief, CP, or packs on completion — they are the audit trail and later missions may cite them.
