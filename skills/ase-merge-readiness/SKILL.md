---
name: ase-merge-readiness
description: Assemble or review a Merge-Readiness Pack — the evidence bundle that proves delivered work meets its Mission Brief by mapping every acceptance criterion to verification evidence. Use when an agent finishes a mission or PR, before requesting review or merge, or when a reviewer wants proof rather than a raw diff.
---

# Merge-Readiness Pack

Template: [template.md](references/template.md). Save to `<missionsPath>/MB-NNNN/merge-readiness/MRP-MB-NNNN-<slug>.md`, under the mission it belongs to, and link it from the PR description. Put the pack's Summary in the PR body. One pack per mission: the ID is `MRP-MB-NNNN`, embedding the mission number, so merge-readiness packs in different missions never collide and no sequence is allocated.

## Repo options

This skill runs only inside a mission, so it never prompts for options itself. Read `selfApproval`, `createPrAtMergeReadiness`, `mergePrOnAccept`, `missionsPath`, and `commitAfterAseAction` from this skill's `references/options.json` (written by `ase-set-options` when the mission was set up). Use `missionsPath` wherever this skill says `ase/missions` (default `ase/missions`). When `commitAfterAseAction` is `true`, commit each pack write with a message naming the artifact; when `false` or unset, leave changes uncommitted (the PR-raise and closure commits in this skill are required regardless — they are part of delivery, not optional bookkeeping). `selfApproval: false` requires a reviewer who is not the mission owner or implementation author; `true` or unset permits the same human, never an agent, and does not alter challenge rules. Stricter runbook or Mentorship Pack reviewer rules still win.

- `createPrAtMergeReadiness: true` or unset — follow “Raising the PR”. When false, hand the human the branch and ready-to-paste body at step 7. Record `pr: pending` until a URL exists.
- `mergePrOnAccept: true` gives standing authority to merge the recorded PR after final acceptance and successful closure. When false or unset, the human merges. See “After closure”.

## Raising the PR (agent)

Reuse an existing PR on re-review. When `createPrAtMergeReadiness` is `true` or unset and there is no PR, raise the pull request without waiting to be asked — use whatever is available, in this order:

1. **GitHub CLI:** `gh pr create --base <target> --head <branch>` (body per "PR body" below).
2. **GitHub MCP server** if configured.
3. **Neither available:** for remote delivery, push the branch and give the human the compare URL (`https://github.com/<owner>/<repo>/compare/<base>...<head>?expand=1`) and ready-to-paste body. For local delivery without a remote, provide the branch, reviewed commit and body. Record `pr: pending` until the link exists.

After the PR exists, record its URL in `pr` and commit. If the PR is pending, retain the reviewed branch and commit as the delivery reference.

## PR body

GitHub renders relative paths as plain text — always link files as absolute URLs pinned to the head branch so reviewers can open them in GitHub:

- File: `https://github.com/<owner>/<repo>/blob/<head-branch>/<path>`
- Directory: `https://github.com/<owner>/<repo>/tree/<head-branch>/<path>`

Structure (keep it scannable; the MRP holds the detail):

```markdown
## Merge-Readiness: MRP-MB-NNNN — <readiness level>

<the pack's Summary section, verbatim — at most 5 lines>

**Mission Brief:** [MB-NNNN@v](<blob url>) · **Runbook:** WR-<slug>@v · **Mentorship:** [MP-MB-NNNN@v](<blob url>)

### Governance artifacts
- [MRP-MB-NNNN](<blob url>) · [RR-MB-NNNN-NN](<blob url>) · [CRP-MB-NNNN-NN](<blob url>) · [CP-MB-NNNN](<blob url>) — link only what exists

### What changed
- <one line per meaningful change, key files/dirs linked>

### Verification
- <each required check: command + result, one line each>
```

Do not paste pack sections other than Summary — link to the pack instead. If `changes required` review feedback produces code changes, update the PR body only if the Summary or verification results changed; the CRP/RR trail carries the detail.

## Assemble (agent)

```
- [ ] 1. Load governing artifacts
- [ ] 2. Run required checks
- [ ] 3. Scope-to-proof map
- [ ] 4. Plan ledger
- [ ] 5. Remaining sections
- [ ] 6. Readiness level and summary
- [ ] 7. Record the reviewed revision and PR URL or pending branch per repo options
```

1. **Load governing artifacts:** current Mission Brief, repo and mission runbooks with required outputs, mission mentorship pack and its sources, Continuity (including inline) and mission RRs. Check the diff against the touch set, ACs, active decisions and risk-tier definitions; use the highest applicable tier and hold for reconciliation if it differs from the brief. Route unrecorded decisions through `ase-consultation-request`. Check routine corrections against the cited AC and evidence.
2. **Run every required check now.** Record the command, result, and output location. Never report a check that was not run; write `not run: <reason>` instead.
3. **Build the scope-to-proof map.** Every `AC-n` → check → evidence → status (`pass` | `fail` | `partial` | `not verified`). Do not omit an AC that failed. Each row's acceptance-property cell must restate the brief's AC text (verbatim or faithful condensation) — never the check method alone; the pack must be reviewable without opening the brief.
4. **Fill the plan ledger.** Compare conceptual plan checkpoints with what was executed. Give every divergence a rationale, plus a Resolution Record if the runbook requires approval for it.
5. **Fill the remaining sections.** Always fill `[core]`. Fill `[extend]` where the runbook requires it or risk tier is high.
6. **Set readiness** to the highest level supported by evidence under the effective runbook. Use `incomplete` if no level is met. Cap readiness at `code-complete` whenever a delivery gate or required challenge is outstanding, including any required reviewer acceptance. Explain blockers in the Summary.
7. **Prepare review.** Record the branch and exact reviewed implementation commit, plus author/model in revision history. Before updating a legacy pack, resolve any RR ID stored in `review_outcome` to its judgment, copy it to `review_resolution` and preserve the round in history. If the link, revision or outcome is uncertain, hold and ask. Leave closed missions frozen. When submitting revised work, preserve prior rounds, reset `review_outcome: pending` and `review_resolution: none`, and reset required challenge to `pending`. Follow the PR creation option. Link the pack or supply the branch and PR body.

Summary rules: five lines at most, covering readiness level, AC status counts, required challenge status, open risks, and decisions needed from the reviewer.

## Challenge gate

Apply the **Risk-tier challenge** rules in `ase-mission-brief` to the current diff and `reviewed_commit`. Low risk needs no challenge. For medium/high, record the strongest reason not to merge, missing ACs, untested failure modes and evidence limitations; the challenge may find no objection only after naming what it checked. Record the commit, challenger and model in the challenge row, keep acceptance pending until satisfied, and mirror pending work in CP. A new implementation commit or governing-requirement change needs a fresh challenge. Legacy medium/high packs without challenge metadata are pending; closed packs stay frozen.

## Delivery gates

Evaluate before review and again at acceptance against the current implementation and governing artifacts. Verify each required check at the stage and condition specified in the effective runbook. Require the current risk tier, satisfied required challenges for the current MB version and reviewed MRP commit, all applicable checks to pass, approved divergences, no unresolved decision or replacement affecting delivery, and empty `pending_consults`, `pending_challenges` and `pending_execution`. Reconcile missing or stale CP data against CRPs, RRs and evidence before treating queues as empty.

A failed AC blocks acceptance. A `partial` or `not verified` AC blocks it unless an active RR explicitly defers that AC and the runbook permits deferral. Preserve the actual status and cite the RR. Deferral cannot waive mandatory checks. Require all technical conditions for `merge-ready` before final acceptance. Evaluate any reviewer condition using the current review RR.

## Review

1. Have the reviewer inspect the Summary, scope-to-proof map, Case Against Merge, risks and supporting evidence. Respond to questions and classify comments via `ase-consultation-request`. For example, adding a missing test for an existing AC within the envelope needs a CP note and fresh evidence. Changing the expected behavior needs a CRP and active RR before implementation. Ask if uncertain.
2. Do not request or record `accept` while required challenge is pending; `changes required` and `reject` remain available. Require an explicit reviewer message naming this MRP and `accept`, `changes required` or `reject`. Record the decision via `ase-resolution-record` against the reviewed revision. While approval is outstanding keep the outcome pending. Capture any reusable lesson as a separate roll-back proposal for the source pack or repo runbook.
3. On RR activation, append one review history row per RR with revision, reviewer, date, outcome and RR ID. Set `review_resolution` to the ID and map the human phrase to `review_outcome` as below. Update the same row on retry. Prior judgments remain historical and cannot authorize a new round.
   - `changes required` → `changes-required`. Keep the mission open. Route each requested change as in step 1. After authorized rework, refresh checks and evidence and resubmit through Assemble.
   - `reject` → `rejected`. Pause the mission, record the hold in brief section 8 and ask the owner to direct rework or supersession. For rework require an explicit resume, then follow the changes-required route. For supersession follow `ase-mission-brief`.
   - `accept` → `accepted` only after the final gate below.

## Final acceptance

Require an active brief, an active acceptance RR for this review, the same reviewed work and passing delivery gates. If blocked, retain the judgment and blocker in history, keep the current outcome pending and hold closure and merge. Recheck once cleared. Changed work or governing requirements require fresh evidence and a new review.

On success, set `review_outcome: accepted`, link the RR, update the round disposition and recalculate readiness including reviewer acceptance. Refresh the Summary and any existing PR body. Close the brief, CP and mission mentorship pack together per `ase-mission-brief`. Record the PR URL or, when pending, the branch and reviewed commit.

Commit closure on the delivery branch. For local review with a pending PR, that commit completes closure. For an existing PR or remote delivery, push the closure commit to the delivery branch. On interruption, reconcile the same review and complete missing closure steps before any merge. Keep later governance edits separate from closed artifacts.

## After closure

With a pending PR, report the branch and commit and wait for an actual PR URL before any merge. Confirm the URL covers the reviewed work and closure commit. If the PR has changed beyond the accepted scope, includes other unaccepted missions, or was closed unmerged, refer it to the human. Keep closed artifacts frozen.

- `mergePrOnAccept: true` — merge the recorded URL with `gh pr merge` using a permitted method. If unavailable or unsuccessful, hand back to the human.
- `false` or unset — report closure and ask the human to complete the repo merge.
