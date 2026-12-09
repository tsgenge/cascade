---
name: ase-continuity-pack
description: Write, update, or resume from a Continuity Pack, the bounded, resumable state of a mission. It covers the current snapshot, decisions and constraints, next steps, dead ends, evidence pointers, and handoff metadata. Use at handoffs, before context compaction, on agent swap, at end of day, when pausing for a consult, or when resuming work on an existing Mission Brief.
---

# Continuity Pack

Template: [template.md](references/template.md). Use one file per mission, at `<missionsPath>/MB-NNNN/continuity/CP-MB-NNNN.md`, overwritten in place (git keeps the history). The number matches the mission. If the Mission Brief sets `continuity_pack: inline`, maintain a `## Current State` section in the brief instead, using the same sections.

**Repo options.** This skill runs only inside a mission, so it never prompts for options itself. Read `missionsPath` from this skill's `references/options.json` (written by `ase-set-options` when the mission was set up) and use it wherever this skill says `ase/missions`; default `ase/missions` when unset.

## When to update

- Handoff to another human or agent
- Before context compaction or a session reset
- Agent swap
- End of day / end of working session
- Raising a Consultation Request Pack (set `pending_consult`)
- A Resolution Record arrives (clear `pending_consult`, record the decision, and set `pending_execution` for any RR whose consequences are not yet applied)
- An ad-hoc decision is made during review or execution outside the envelope — but only record it in **Decisions and constraints** once its Resolution Record is approved (`status: active`); until then note it under Current snapshot as `pending RR-NNNN`
- Mission merge is approved — final update: set `status: closed`, record the merge reference (PR URL / merge commit) in **Current snapshot**, confirm `pending_consult`/`pending_execution` are empty. Do not clear or delete the pack; CRPs and RRs link back to it and git keeps the history.

## Update workflow

1. Set `updated`, `reset_reason`, `owner` (owner of the next action), and `mission_version`. On closure set `status: closed` instead of a reset reason.
2. Rewrite **Current snapshot** to show what is true now. Replace stale content; do not append a log.
3. Add new decisions. Link each to its Resolution Record, or mark it `within envelope` if the agent was allowed to make it. Never record an out-of-envelope decision as settled in **Decisions and constraints** without a linked, approved Resolution Record — CP entries are not a substitute for CRP/RR.
4. List the smallest concrete next actions. If a resolution's consequences are recorded but not yet applied, the first next action is `Execute RR-NNNN` and the RR ID stays in `pending_execution` until the work is done and verified.
5. Add every abandoned approach to **Dead ends**. Never remove dead ends.
6. Point to evidence (test runs, benchmarks, branches, logs). Do not paste it.
7. Keep each section short enough to read in under a minute. Compact by summarising, never by dropping decisions or dead ends.

## Resume workflow

1. Read the Mission Brief at `mission_version`. If the brief is newer, read section 8 for the deltas.
2. Read this pack, the Resolution Records it links, and the mission mentorship pack (`mentorship:` on the brief). If any of its `sources` is behind the current source pack version, refresh it (`ase-mentorship-pack`) before continuing.
3. Verify the snapshot against reality (`git status`, branch, quick test run). Record any discrepancies under Current snapshot before continuing.
4. Start from **Next steps**, and clear `pending_execution` entries as their consequences are applied and verified. Do not re-explore **Dead ends** without new evidence.

## Human review at handoff

Check that `owner` is right, the next steps are actionable, and any pending consult is routed.
