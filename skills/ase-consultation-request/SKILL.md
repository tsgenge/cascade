---
name: ase-consultation-request
description: Raise a Consultation Request Pack, a structured, routable escalation that asks a human or role to decide at a decision boundary. It contains routing metadata, a one-sentence decision statement, options and trade-offs, evidence, blast radius and rollback, and a crisp question. Use when an agent hits a must-escalate decision, a Workflow Runbook escalation trigger, or anything outside the Mission Brief autonomy envelope, when human feedback changes agreed requirements, when a verbal decision needs retrospective confirmation, or when a human wants a decision framed for someone else.
---

# Consultation Request Pack

Template: [template.md](references/template.md). Save to `<missionsPath>/MB-NNNN/consults/CRP-MB-NNNN-NN-<slug>.md`, under the mission it belongs to. The ID embeds the mission number, so consults in different missions never collide. Allocate `NN` within the mission only: search `<missionsPath>/MB-NNNN/consults/` for the highest existing `CRP-MB-NNNN-` sequence and add one, starting at `01`.

**Repo options.** This skill runs only inside a mission, so it never prompts for options itself. Read `missionsPath` and `commitAfterAseAction` from this skill's `references/options.json` (written by `ase-set-options` when the mission was set up) and use `missionsPath` wherever this skill says `ase/missions`; default `ase/missions` when unset. When `commitAfterAseAction` is `true`, commit each pack create, update, or resolution with a message naming the artifact; when `false` or unset, leave changes uncommitted.

## When to raise one

- A Mission Brief must-escalate item or consult trigger
- A Workflow Runbook `T-n` condition
- A decision not covered by the autonomy envelope
- A Mentorship Pack contradiction that the pack's own rules cannot resolve

Classify human input by its effect, including chat, calls, PR comments and direct edits. A runbook trigger, envelope breach or change to agreed behavior, scope, approach, constraints or public surface takes precedence over routine discretion. Stop the affected path and consult before applying it. If the intent is unclear, quote the comment and ask what behavior is expected.

For an in-envelope correction that only implements or proves an existing acceptance property (e.g. a missing tie-break test), cite the comment and AC in Continuity, correct it under existing execution authority and refresh the evidence. Record other allowed decisions there too. A reusable lesson can separately prompt a source Mentorship Pack proposal.

## Workflow

1. **Stop** work on the affected path. Continue unaffected work only if the envelope allows it.
2. **Create** the pack from the template with `status: open`. Fill all routing metadata.
3. **Cite the trigger:** a full runbook trigger ID, brief envelope item, or the affected brief section and source of an ad-hoc change.
4. **Gather evidence by running things:** benchmarks, tests, repro steps, query plans, data volume counts. Label estimates as estimates.
5. **Write 2–3 viable options.** Include defer or do-nothing only if it is genuinely viable. Give each option its own blast radius and rollback.
6. **Recommend** one option, then end with a single crisp question that can be answered by naming an option.
7. **Update the Continuity Pack:** add this CRP's ID to `pending_consults` (multiple open CRPs are allowed), set `reset_reason: consult-pending`, and the routing hints.
8. **Notify the human** in three lines: CRP ID and target role, urgency, the question.

## Quality check

- The decision statement is one sentence.
- The target role can decide from this pack and its links alone.
- Every option states its risk, cost, and timeline.
- Facts are separated from estimates.

## Handling replies

If the target is ambiguous, first ask which CRP the reply concerns. Record the speaker, date, original words and source (link or meeting reference) under **Follow-up**. For questions, new constraints or ambiguous replies, set `answered`, respond with evidence, revise the options and ask one focused question. Keep both `open` and `answered` in `pending_consults`. Never infer a decision from “looks good”.

Confirm the target role and require the human to name this CRP and the option or outcome. Use `ase-resolution-record`. While the RR is draft, keep the consult pending and note its draft ID in Continuity. Only RR activation sets `resolved` and `resolution`, removes this ID from the queue and records any remaining work. Report whether execution still needs authorization.

If the target role explicitly withdraws a named unresolved request, record who, when and why, set `withdrawn`, leave `resolution: none` and remove only its ID from Continuity. Mark the related draft as withdrawn in its history and leave it inactive. Reassess the trigger before proceeding. If it still applies, keep the path blocked and route a replacement consult.

## Retrospective packs

For a decision discovered after the fact, follow the same open → confirmation → active RR process. Set `created` to the discovery date. Mark **Follow-up** “raised retrospectively”, preserve the original source and distinguish work already applied from remaining work. Record actual alternatives and known evidence, flagging missing details. Ask the responsible human to confirm against the new ID before drafting the RR. Verify existing changes against the approved outcome before scheduling any further work.

## Example (abridged)

- **Mission:** add sort by relevance. **Trigger:** `WR-backend T-1` (schema change).
- **Decision statement:** Add a new indexed relevance field, or compute relevance on read?
- **Option A:** Schema change with migration, backfill, and phased rollout.
- **Option B:** Compute on read with caching. No schema change, but higher CPU risk.
- **Evidence:** benchmark of B on production-sized data; effort and risk list for A; test impact notes.
- **Question:** Approve A with phased rollout and backfill, or require B until the next release window?
