---
name: ase-set-options
description: Set or update per-repo options for the Agentic Software Engineering skills. It prompts the human for each unset option, one at a time, and writes the answers into each skill's own references/options.json inside the repo's skills folder. Use when ase-mission-brief, ase-mentorship-pack, or ase-workflow-runbook finds missing or incomplete options, or when a human wants to change how the ASE skills behave in this repo. Mission-scoped skills (continuity-pack, consultation-request, merge-readiness, resolution-record) only read options; they never invoke this skill.
---

# Set Options

ASE skills keep their per-repo options in a `references/options.json` file inside their own skill folder (`<skill-folder>/references/options.json`). Each skill reads only its own file. This skill is the single place that prompts for and writes those files.

Options belong to the repo where the agent is working. Resolve each skill folder wherever it is installed in the repo (`skills/`, `.cursor/skills/`, `.claude/skills/`, etc.). Never write options into a personal or global skill store outside the repo.

## Options

| Option | Declared by | Values |
|---|---|---|
| Commit after each stage / ASE action (`commitAfterAseAction`) | all artifact skills (same list as `missionsPath`) | `true` \| `false`; unset behaves as `false` |
| Human self-approval (`selfApproval`) | MB + MRP + RR | `true` (default, solo-friendly) lets the same human hold approval roles; `false` requires separate humans. Never permits agent approval or changes challenge rules |
| Path for core mentorship packs (`mentorshipPackPath`) | `ase-mission-brief`, `ase-mentorship-pack` | repo-relative path, e.g. `docs/constitution` |
| Path for core workflow runbooks (`workflowRunbookPath`) | `ase-mission-brief`, `ase-workflow-runbook` | repo-relative path, e.g. `docs/runbooks` |
| Mission artifact root (`missionsPath`) | all artifact skills: `ase-mission-brief`, `ase-mentorship-pack`, `ase-workflow-runbook`, `ase-merge-readiness`, `ase-continuity-pack`, `ase-consultation-request`, `ase-resolution-record` | repo-relative path, default `ase/missions` |
| Create PRs at merge readiness (`createPrAtMergeReadiness`) | `ase-merge-readiness` | `true` \| `false` |
| Merge the PR on MRP accept (`mergePrOnAccept`) | `ase-merge-readiness` | `true` \| `false` |

Default paths when the human has no preference: `docs/constitution`, `docs/runbooks`, and `ase/missions`. For path prompts, propose the default and accept it when the human just hits return.

Path options are repo-level settings declared by more than one skill so each skill works standalone. Prompt once per option and write the same value into every declaring skill's `references/options.json` so they cannot drift apart.

## Workflow

```
- [ ] 1. Read current options
- [ ] 2. Identify unset options
- [ ] 3. Prompt for each unset option, in turn
- [ ] 4. Write options files
- [ ] 5. Confirm
```

1. **Read current options.** For each skill that declares options (`ase-mission-brief`, `ase-mentorship-pack`, `ase-workflow-runbook`, `ase-merge-readiness`, `ase-continuity-pack`, `ase-consultation-request`, `ase-resolution-record`), read `<skill-folder>/references/options.json` if the skill is installed. Treat a missing file, a missing key, or an invalid value (wrong type, empty path, path that does not exist in the repo) as unset. A skill that is not installed counts as fully unset for the options it declares.
2. **Identify unset options.** List every option that is unset. If the human invoked this skill directly to change values, treat named options as unset even if files exist.
3. **Prompt for each unset option, in turn.** Ask one question at a time; do not batch. For booleans offer Yes/No. For paths, state the default (e.g. "missions path [ase/missions]:") and treat an empty answer — the human just hitting return — as accepting the default; verify the directory exists before accepting any value (create it first if the human confirms a new path should be made). Do not guess answers. If the human skips an option, leave it unset and report it at the end.
4. **Write options files.** For each skill, group its options into one `references/options.json` inside that skill's folder:
   - If the skill folder already exists, write `references/options.json` inside it, preserving any existing keys the human did not change.
   - If the skill folder does not exist in the repo, create it under the repo's skills directory (e.g. `skills/`) containing only `references/options.json`. Do not create `SKILL.md` or other skill files; the options file pre-seeds the skill for whenever it is installed. When installing the skill later, merge its folder contents without deleting `references/`.
   - Option keys: `commitAfterAseAction` (all artifact skills); `selfApproval` (MB + MRP + RR, default `true`); `mentorshipPackPath` (MB + mentorship-pack); `workflowRunbookPath` (MB + workflow-runbook); `missionsPath` (all seven artifact skills); `createPrAtMergeReadiness` and `mergePrOnAccept` (MRP).
   - When writing a path option, ensure the directory exists in the repo; if it does not, create it (add a `.gitkeep` if it would otherwise be empty) so the configured path always resolves.
5. **Confirm.** Show the human the final contents of every file written and list any options still unset.

## Notes

- Options are per-repo. Two repos can set different values; each keeps its own `skills/*/references/options.json`.
- This skill never edits `SKILL.md` files or templates.
- If invoked standalone with no missing options, ask the human which option they want to change before prompting.
