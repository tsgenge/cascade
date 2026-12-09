---
name: ase-merge-readiness
description: Assemble or review a Merge-Readiness Pack — the evidence bundle that proves delivered work meets its Mission Brief by mapping every acceptance criterion to verification evidence. Use when an agent finishes a mission or PR, before requesting review or merge, or when a reviewer wants proof rather than a raw diff.
---

# Merge-Readiness Pack

Template: [template.md](references/template.md). Save to `<missionsPath>/MB-NNNN/merge-readiness/MRP-NNNN-<slug>.md`, under the mission it belongs to, and link it from the PR description. Put the pack's Summary in the PR body. Allocate `NNNN` repo-wide: search `<missionsPath>/**/merge-readiness/` for the highest existing `MRP-` number and add one. Do not restart numbering inside a mission folder.

## Repo options

This skill runs only inside a mission, so it never prompts for options itself. Read `createPrAtMergeReadiness` and `missionsPath` from this skill's `references/options.json` (written by `ase-set-options` when the mission was set up). Use `missionsPath` wherever this skill says `ase/missions` (default `ase/missions`).

- `createPrAtMergeReadiness: true` — follow "Raising the PR" and open the PR without waiting to be asked. Unset (`null`) behaves as `true`, matching the original always-raise behavior.
- `createPrAtMergeReadiness: false` — assemble the pack and stop at step 7's pack completion; give the human the branch and the ready-to-paste PR body, and record `pr: pending` until they confirm a PR exists.

## Raising the PR (agent)

When `createPrAtMergeReadiness` is `true`, raise the pull request without waiting to be asked — use whatever is available, in this order:

1. **GitHub CLI:** `gh pr create --base <target> --head <branch>` (body per "PR body" below).
2. **GitHub MCP server** if configured.
3. **Neither available:** push the branch, then give the human the compare URL (`https://github.com/<owner>/<repo>/compare/<base>...<head>?expand=1`) and the ready-to-paste body. Record `pr: pending` in the pack frontmatter until the link exists.

After the PR exists, set `pr:` in the pack frontmatter to its URL and commit.

## PR body

GitHub renders relative paths as plain text — always link files as absolute URLs pinned to the head branch so reviewers can open them in GitHub:

- File: `https://github.com/<owner>/<repo>/blob/<head-branch>/<path>`
- Directory: `https://github.com/<owner>/<repo>/tree/<head-branch>/<path>`

Structure (keep it scannable; the MRP holds the detail):

```markdown
## Merge-Readiness: MRP-NNNN — <readiness level>

<the pack's Summary section, verbatim — at most 5 lines>

**Mission Brief:** [MB-NNNN@v](<blob url>) · **Runbook:** WR-<slug>@v · **Mentorship:** [MP-MB-NNNN@v](<blob url>)

### Governance artifacts
- [MRP-NNNN](<blob url>) · [RR-NNNN](<blob url>) · [CRP-NNNN](<blob url>) · [CP-MB-NNNN](<blob url>) — link only what exists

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
- [ ] 7. Raise the PR when `createPrAtMergeReadiness` is `true` (otherwise hand branch + PR body to the human); record URL in pack frontmatter
```

1. **Load governing artifacts:** the Mission Brief at its current version, the repo Workflow Runbook (`runbook:`) and the mission runbook (`mission_runbook:`) if one exists, together with their required outputs, the mission mentorship pack with its source pack versions, and all Resolution Records for the mission. Verify every post-brief decision has a linked RR — scan the diff for changes not covered by an AC or RR.
2. **Run every required check now.** Record the command, result, and output location. Never report a check that was not run; write `not run: <reason>` instead.
3. **Build the scope-to-proof map.** Every `AC-n` → check → evidence → status (`pass` | `fail` | `partial` | `not verified`). Do not omit an AC that failed. Each row's acceptance-property cell must restate the brief's AC text (verbatim or faithful condensation) — never the check method alone; the pack must be reviewable without opening the brief.
4. **Fill the plan ledger.** Compare conceptual plan checkpoints with what was executed. Give every divergence a rationale, plus a Resolution Record if the runbook requires approval for it.
5. **Fill the remaining sections.** Always fill `[core]`. Fill `[extend]` where the runbook requires it or risk tier is high.
6. **Set the readiness level** using the runbook definitions (repo runbook as modified by the mission runbook). Any `fail` or unapproved divergence means not merge-ready; say so in the Summary.
7. **Raise the PR** and record its URL in the pack frontmatter (see "Raising the PR" and "PR body").

Summary rules: five lines at most, covering readiness level, AC status counts, open risks, and decisions needed from the reviewer.

## Review (human)

1. Read the Summary, then the scope-to-proof map, then Risk and rollout.
2. Drill into the verification bundle, plan ledger, and audit trail only as needed. Open the diff for the areas the pack flags or that you doubt.
3. Decide `accept`, `changes required`, or `reject`. The reviewer's message must name this pack and one of those outcomes. If it does not, ask before recording anything. Record it with `ase-resolution-record`, linking this MRP. If `changes required` leads to code changes, each decision-bearing change needs its own CRP+RR (retrospective packs allowed) before re-review; the agent must not apply review feedback silently.
4. If the review revealed a reusable lesson, propose a source Mentorship Pack update (not a mission pack edit) or a repo Workflow Runbook gate or trigger through the Resolution Record's roll-back section. Mission-runbook deviations that proved generally useful are promotion candidates for the repo runbook; record them as such in the RR.
5. **On `accept` + merge:** close the mission artifacts — Continuity Pack `status: closed` with the merge reference, Mission Brief `status: done` (see `ase-mission-brief` "Closing a mission"), mission mentorship pack `status: closed`. Do not delete any of them.
