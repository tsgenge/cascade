---
name: ase-resolution-record
description: Record a Resolution Record — the durable version-controlled decision that closes a Consultation Request Pack or a merge review, capturing outcome, rationale, approvals, linked evidence, and roll-back. Use when a human answers a consult, accepts or rejects merge-ready work, makes a decision that should outlive the chat, or supersedes an earlier decision.
---

# Resolution Record

Template: [template.md](references/template.md). Save to `<missionsPath>/MB-NNNN/resolutions/RR-NNNN-<slug>.md`, under the mission it belongs to. Allocate `NNNN` repo-wide: search `<missionsPath>/**/resolutions/` for the highest existing `RR-` number and add one. Do not restart numbering inside a mission folder.

**Repo options.** This skill runs only inside a mission, so it never prompts for options itself. Read `missionsPath` from this skill's `references/options.json` (written by `ase-set-options` when the mission was set up) and use it wherever this skill says `ase/missions`; default `ase/missions` when unset.

**Repo paths.** Resolve `<mentorshipPackPath>` from this repo's `ase-mentorship-pack` skill `references/options.json` and `<workflowRunbookPath>` from `ase-workflow-runbook`'s; use the defaults (`docs/constitution/`, `docs/runbooks/`) when unset.

## Authorship (risk-tiered)

The default policy below applies unless the Mentorship Pack's governance section defines its own:

| Risk tier | Who may write it | Approval before `status: active` |
|---|---|---|
| low | Agent records the human's decision | Decision-maker named; no further review |
| medium | Agent drafts | Decision-maker reviews the record |
| high | Agent drafts | Named approver with authority for the area reviews and signs off |

## Workflow

1. **Capture the decision** in one sentence, in the human's words. The message must name the Consultation Request Pack or Merge-Readiness Pack and the outcome (which option, or `accept` / `changes required` / `reject`). If it does not, stop and ask. If you would have to paraphrase, restate the sentence and wait for confirmation before drafting.
2. **Link** the triggering CRP and/or MRP. Do not copy content those packs already hold.
3. **Rationale:** say why the option was chosen and what was rejected, and why.
4. **Constraints and follow-on rules:** state them as `MUST` / `SHOULD` statements that future work can check.
5. **Roll-back:** for each target (Mentorship Pack, Workflow Runbook, Mission Brief template / active brief), either propose the concrete edit or write `none`. Mentorship roll-back targets a source pack in `<mentorshipPackPath>` (default `docs/constitution/`), cited by rule (`MP-<slug>@<v>#R-n`) or as a new rule; never a mission pack. Workflow Runbook roll-back targets the repo runbook in `<workflowRunbookPath>` (default `docs/runbooks/`) for reusable gates, checks, and triggers; mission runbooks (`WR-MB-NNNN`) are per-mission records and are only edited to reflect decisions inside that mission. Apply edits only after approval, link the resulting versions, and refresh any active mission pack that lists the changed source.
6. **Supersession:** if this replaces an earlier record, set `supersedes` here, and on the old record set `superseded_by` and `status: superseded`.
7. **Set `status: active`** once approval matches the tier.
8. **Close the loop:**
   - CRP → `status: resolved`, `resolution: RR-NNNN`
   - MRP → `review_outcome` set to this RR
   - Mission Brief → if the decision changes it, bump `version`, add a section 8 row, add the RR to `resolutions`
   - Continuity Pack → clear `pending_consult`, add the RR to `resolutions`, and set `pending_execution: [RR-NNNN]` unless the human explicitly directed immediate execution in the same message. Add `Execute RR-NNNN` as the first next action so a fresh agent can pick up the work.
9. **Stop.** Closing the loop ends the resolution workflow. A resolution records a decision; it does not authorize executing its consequences. Do not change code, docs, config, or tests in the same turn unless the human's message explicitly directs implementation (e.g. "resolve and apply", "implement option A"). Otherwise report the closed-loop state (RR ID, CRP resolved, CP updated, `pending_execution` set) and await instruction.

## Never

- Record a decision the human did not make.
- Mark a record `active` without the approval its tier requires.
- Leave the roll-back section blank. Write `none` explicitly.
- Treat a resolution as authorization to implement the decided changes — execution is a separate step signalled via the Continuity Pack's `pending_execution`.
- Leave a resolved RR's consequences unrecorded: if work remains, it must appear in the Continuity Pack (`pending_execution` + next actions) so a separate agent can find it.
