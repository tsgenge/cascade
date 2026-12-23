---
name: ase-continuity-pack
description: Write, update, or resume from a Continuity Pack, the bounded, resumable state of a mission. It covers the current snapshot, decisions and constraints, next steps, dead ends, evidence pointers, and handoff metadata. Use at handoffs, before context compaction, on agent swap, at end of day, when pausing for a consult, or when resuming work on an existing Mission Brief.
---

# Continuity Pack

Template: [template.md](references/template.md). Keep one pack at `<missionsPath>/MB-NNNN/continuity/CP-MB-NNNN.md`, updated in place. For `continuity_pack: inline`, put the same metadata in a fenced YAML block under the brief's **Current State**, followed by the same sections as subheadings. Keep CP status, queues and resolutions local to this block. Use this storage choice for every skill that reads or writes Continuity.

**Repo options.** This skill runs only inside a mission, so it never prompts for options itself. Read `missionsPath` and `commitAfterAseAction` from this skill's `references/options.json` (written by `ase-set-options` when the mission was set up) and use `missionsPath` wherever this skill says `ase/missions`; default `ase/missions` when unset. When `commitAfterAseAction` is `true`, commit each pack update with a message naming the artifact; when `false` or unset, leave changes uncommitted.

## When to update

- Handoff to another human or agent
- Before context compaction or a session reset
- Agent swap
- End of day / end of working session
- A consult opens, receives follow-up, resolves or is withdrawn. Keep open and answered IDs in `pending_consults` until withdrawal or RR activation.
- A decision awaits approval. Identify the draft RR and owner in **Current snapshot** until activation.
- An RR activates, gets superseded, receives execution authority or has work applied or verified. Retain the decision history.
- Final acceptance or owner-directed mission supersession. Follow `ase-mission-brief` for the closure reference and disposition of outstanding work. Close only with all queues empty.

## Update workflow

1. Set `updated`, `reset_reason`, `owner` (owner of the next action), and `mission_version`. On closure set `status: closed` instead of a reset reason.
2. Rewrite **Current snapshot** to show what is true now. Replace stale content; do not append a log.
3. Add new decisions. Link each to its Resolution Record, or mark it `within envelope` if the agent was allowed to make it. Never record an out-of-envelope decision as settled in **Decisions and constraints** without a linked, approved Resolution Record — CP entries are not a substitute for CRP/RR.
4. Mirror each required unsatisfied MB/MRP challenge as `ID@version-or-commit` in `pending_challenges`; set its owner and routing, and use `reset_reason: challenge-pending` when it caused this snapshot. Remove only a target whose current challenge is satisfied. Before a CP exists, the MB/MRP holds this state; create the CP at the first reset or handoff.
5. List the smallest concrete next actions. Keep each RR with unfinished mission consequences in `pending_execution` through verification. Under **Execution authority**, record the RR ID, exact instruction, speaker, source, date and scope, or mark it awaiting instruction. Use “Await authorization for <RR ID>” until authorized. Then list “Execute <RR ID>” and what remains. A queue entry or next action alone grants no authority.
6. Add every abandoned approach to **Dead ends**. Never remove dead ends.
7. Point to evidence (test runs, benchmarks, branches, logs). Do not paste it.
8. Keep each section short enough to read in under a minute. Compact by summarising, never by dropping decisions or dead ends.

## Resume workflow

1. Check the current brief and CP first. Inspect closed or superseded missions read-only. For held briefs follow `ase-mission-brief` activation or resume rules. Require an active brief and open CP for execution. Read section 8 for changes since `mission_version`.
2. Load the governing runbooks, mission mentorship pack, linked RRs, pending consults and proposed replacements. Refresh stale mentorship per `ase-mentorship-pack`. Reconcile all queues against the artifacts, including interrupted activation and current MB/MRP challenge status. Pause affected work on discrepancies, open triggers, conflicting decisions or an unsatisfied required challenge.
3. Verify branch, working tree and evidence against **Current snapshot**. Record drift and pass the repo and mission runbook entry gates before work.
4. For each queued RR verify it is active, still applicable and explicitly authorized for the remaining work. “Resume MB-0001” allows ordinary authorized work only. If authority is missing or stale, ask “Should I execute RR-MB-0001-01?” and hold that item. Record the reply before execution.
5. Continue from verified progress, preserving unrelated items. Remove an ID and its next action only after its consequences are verified or explicitly reconciled on supersession. Record evidence. Revisit dead ends only with new evidence.

## Human review at handoff

Check that `owner` is right, the next steps are actionable, and every pending consult and challenge is routed.
