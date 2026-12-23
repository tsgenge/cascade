---
name: ase-resolution-record
description: Record a Resolution Record — the durable version-controlled decision that closes a Consultation Request Pack or a merge review, capturing outcome, rationale, approvals, linked evidence, and roll-back. Use when a human decides a named consult, gives a merge review judgment, makes a decision that should outlive the chat, or supersedes an earlier decision.
---

# Resolution Record

Template: [template.md](references/template.md). Save to `<missionsPath>/MB-NNNN/resolutions/RR-MB-NNNN-NN-<slug>.md`, under the mission it belongs to. The ID embeds the mission number, so records in different missions never collide. Allocate `NN` within the mission only: search `<missionsPath>/MB-NNNN/resolutions/` for the highest existing `RR-MB-NNNN-` sequence and add one, starting at `01`.

**Repo options.** This skill runs only inside a mission, so it never prompts for options itself. Read `selfApproval`, `missionsPath` and `commitAfterAseAction` from this skill's `references/options.json` (written by `ase-set-options` when the mission was set up) and use `missionsPath` wherever this skill says `ase/missions`; default `ase/missions` when unset. When `commitAfterAseAction` is `true`, commit each record write and loop-closure update with a message naming the artifact; when `false` or unset, leave changes uncommitted. `selfApproval: true` or unset lets the same human decide and approve; `false` requires a different human approver for medium/high RRs. It never permits agent approval and does not alter MB/MRP challenge rules. A stricter Mentorship Pack approval policy still wins.

**Repo paths.** Resolve `<mentorshipPackPath>` from this repo's `ase-mentorship-pack` skill `references/options.json` and `<workflowRunbookPath>` from `ase-workflow-runbook`'s; use the defaults (`docs/constitution/`, `docs/runbooks/`) when unset.

## Authorship (risk-tiered)

The default policy below applies unless the Mentorship Pack's governance section defines its own:

| Risk tier | Who may write it | Approval before `status: active` |
|---|---|---|
| low | Agent records the human's decision | Decision-maker named; no further review |
| medium | Agent drafts | Human reviews the record, subject to `selfApproval` |
| high | Agent drafts | Named approver with authority for the area reviews and signs off |

## Workflow

1. **Capture the decision** in one sentence, in the human's words. The message must name the Consultation Request Pack or Merge-Readiness Pack and the outcome (which option, or `accept` / `changes required` / `reject`). If it does not, stop and ask. If you would have to paraphrase, restate the sentence and wait for confirmation before drafting.
2. **Link** the triggering CRP and/or MRP. Do not copy content those packs already hold.
3. **Rationale:** say why the option was chosen and what was rejected, and why.
4. **Constraints and follow-on rules:** state them as `MUST` / `SHOULD` statements that future work can check.
5. **Roll-back:** for each target (Mentorship Pack, Workflow Runbook, Mission Brief template / active brief), either propose the concrete edit or write `none`. Mentorship roll-back targets a source pack in `<mentorshipPackPath>` (default `docs/constitution/`), cited by rule (`MP-<slug>@<v>#R-n`) or as a new rule; never a mission pack. Workflow Runbook roll-back targets the repo runbook in `<workflowRunbookPath>` (default `docs/runbooks/`) for reusable gates, checks, and triggers; mission runbooks (`WR-MB-NNNN`) are per-mission records and are only edited to reflect decisions inside that mission. Apply edits only after approval, link the resulting versions, and refresh any active mission pack that lists the changed source.
6. **Stage the decision.** Keep the RR `draft` until the required review is complete. Confirm the triggering pack still needs this decision, the decision-maker has authority, approval roles satisfy `selfApproval`, and scope and tier remain current. A withdrawn consult or obsolete review revision invalidates the draft. Record the approval evidence. For a replacement, name the prior active RR in `supersedes`. Leave that record in force and flag conflicting work as held in Continuity during review. If the proposal lapses, record its disposition and reassess that hold.
7. **Activate and reconcile together.** Once approved, set `status: active` and update the following as one logical change. On interruption, finish reconciling the same IDs before any execution or closure. Reuse existing links and queue entries on retry.
   - For a replacement, mark the prior RR `superseded`, set its `superseded_by`, preserve its history and reconcile partial work against the replacement. Retire obsolete queue entries, instructions and next actions. Carry any remaining obligations into the new decision. Seek fresh authority for changed work.
   - For each confirmed CRP, set `status: resolved` and `resolution` to this RR ID. Remove only those IDs from `pending_consults`.
   - If the brief changes, follow `ase-mission-brief` section 8 rules once, including a version bump and RR link for a decision. Sync the CP's `mission_version`.
   - Add this RR to CP `resolutions`. Verify prior work, then queue every unfinished mission consequence in `pending_execution` before implementation, even for “resolve and apply”. Record any explicit execution instruction and scope per `ase-continuity-pack`. Keep proposed repo governance edits in this record's roll-back section for separate approval.
   - For an MRP, return the active RR to `ase-merge-readiness` to record the review round and handle the outcome, including gated closure. A review judgment by itself creates no implementation task.
8. **Check execution authority.** Report the decision, remaining gates and queued IDs. Stop by default. Only implement explicitly authorized consequences of the approved decision, after checking the Continuity resume gates. A combined direction such as “CRP-MB-0001-01, implement option A” can supply that authority. If the decision changes, confirm again. Review bookkeeping and the configured post-closure merge follow the delivery skill.

## Never

- Record a decision the human did not make.
- Mark a record `active` without the approval its tier requires.
- Leave the roll-back section blank. Write `none` explicitly.
- Infer execution authority from an active RR, a queue item or a handoff.
- Leave unfinished mission work out of Continuity, including work authorized for immediate execution.
