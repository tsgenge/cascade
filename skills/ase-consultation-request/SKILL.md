---
name: ase-consultation-request
description: Raise a Consultation Request Pack, a structured, routable escalation that asks a human or role to decide at a decision boundary. It contains routing metadata, a one-sentence decision statement, options and trade-offs, evidence, blast radius and rollback, and a crisp question. Use when an agent hits a must-escalate decision, a Workflow Runbook escalation trigger, or anything outside the Mission Brief autonomy envelope, or when a human wants a decision framed for someone else.
---

# Consultation Request Pack

Template: [template.md](references/template.md). Save to `<missionsPath>/MB-NNNN/consults/CRP-NNNN-<slug>.md`, under the mission it belongs to. Allocate `NNNN` repo-wide: search `<missionsPath>/**/consults/` for the highest existing `CRP-` number and add one. Do not restart numbering inside a mission folder.

**Repo options.** This skill runs only inside a mission, so it never prompts for options itself. Read `missionsPath` from this skill's `references/options.json` (written by `ase-set-options` when the mission was set up) and use it wherever this skill says `ase/missions`; default `ase/missions` when unset.

## When to raise one

- A Mission Brief must-escalate item or consult trigger
- A Workflow Runbook `T-n` condition
- A decision not covered by the autonomy envelope
- A Mentorship Pack contradiction that the pack's own rules cannot resolve

Do not raise one for decisions inside the envelope. Make those decisions and note them in the Continuity Pack.

## Workflow

1. **Stop** work on the affected path. Continue unaffected work only if the envelope allows it.
2. **Create** the pack from the template with `status: open`. Fill all routing metadata.
3. **Cite the trigger:** a `WR-<slug> T-n` ID or a Mission Brief envelope item.
4. **Gather evidence by running things:** benchmarks, tests, repro steps, query plans, data volume counts. Label estimates as estimates.
5. **Write 2–3 viable options.** Include defer or do-nothing only if it is genuinely viable. Give each option its own blast radius and rollback.
6. **Recommend** one option, then end with a single crisp question that can be answered by naming an option.
7. **Update the Continuity Pack:** set `pending_consult`, `reset_reason: consult-pending`, and the routing hints.
8. **Notify the human** in three lines: CRP ID and target role, urgency, the question.

## Quality check

- The decision statement is one sentence.
- The target role can decide from this pack and its links alone.
- Every option states its risk, cost, and timeline.
- Facts are separated from estimates.

## After the decision

The human's answer must name this pack and the option or outcome. A question, a new constraint, or an unclear choice is not a decision: ask, or set `status: answered`, add the reply under **Follow-up**, and revise the pack. Use `ase-resolution-record` only after the decision is explicit. Then set this pack to `status: resolved` and `resolution: RR-NNNN`.

Resolving the pack closes the **decision loop** only — it does not execute the decision. The Resolution Record must leave the Continuity Pack's `pending_execution` set (and `Execute RR-NNNN` as a next action) unless the human explicitly directed immediate execution. A separate agent resuming from the pack should find the remaining work there.

## Retrospective packs

When a decision boundary is discovered *after* the decision was already made (post-implementation review, PR comments, verbal direction), you may still raise a pack: set `status: resolved`, `resolution: RR-NNNN` at creation, note "raised retrospectively" under **Follow-up**, and set `created` to the date the boundary was identified. The pack exists to make the decision auditable and routable — do not skip it because the decision already happened.

## Example (abridged)

- **Mission:** add sort by relevance. **Trigger:** `WR-backend T-1` (schema change).
- **Decision statement:** Add a new indexed relevance field, or compute relevance on read?
- **Option A:** Schema change with migration, backfill, and phased rollout.
- **Option B:** Compute on read with caching. No schema change, but higher CPU risk.
- **Evidence:** benchmark of B on production-sized data; effort and risk list for A; test impact notes.
- **Question:** Approve A with phased rollout and backfill, or require B until the next release window?
