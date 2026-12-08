---
name: ase-resolution-record
description: Record a Resolution Record (Agentic Software Engineering, Ahmed E. Hassan), the durable, version-controlled decision that closes a Consultation Request Pack or a Merge-Readiness Pack review. It contains the decision outcome, rationale, constraints and follow-on rules, approvals, linked evidence, roll-back into Mentorship Packs, Workflow Runbooks, and Mission Briefs, and supersession. Use when a human answers a consult, accepts or rejects merge-ready work, makes a decision that should outlive the chat, or supersedes an earlier decision.
---

# Resolution Record

Template: [template.md](template.md). Save to `ase/missions/MB-NNNN/resolutions/RR-NNNN-<slug>.md`, under the mission it belongs to. Allocate `NNNN` repo-wide: search `ase/missions/**/resolutions/` for the highest existing `RR-` number and add one. Do not restart numbering inside a mission folder.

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
5. **Roll-back:** for each target (Mentorship Pack, Workflow Runbook, Mission Brief template / active brief), either propose the concrete edit or write `none`. Mentorship roll-back targets a source pack in `docs/constitution/`, cited by rule (`MP-<slug>@<v>#R-n`) or as a new rule; never a mission pack. Workflow Runbook roll-back targets the repo runbook in `docs/runbooks/` for reusable gates, checks, and triggers; mission runbooks (`WR-MB-NNNN`) are per-mission records and are only edited to reflect decisions inside that mission. Apply edits only after approval, link the resulting versions, and refresh any active mission pack that lists the changed source.
6. **Supersession:** if this replaces an earlier record, set `supersedes` here, and on the old record set `superseded_by` and `status: superseded`.
7. **Set `status: active`** once approval matches the tier.
8. **Close the loop:**
   - CRP → `status: resolved`, `resolution: RR-NNNN`
   - MRP → `review_outcome` set to this RR
   - Mission Brief → if the decision changes it, bump `version`, add a section 8 row, add the RR to `resolutions`
   - Continuity Pack → clear `pending_consult` and add the decision

## Never

- Record a decision the human did not make.
- Mark a record `active` without the approval its tier requires.
- Leave the roll-back section blank. Write `none` explicitly.
