---
id: CRP-0002
title: System.CommandLine — stay on beta or upgrade to stable (code change required)
status: resolved
owner: Devin (agent/session)
target_role: Tim Genge
risk_tier: medium
urgency: blocking
trigger: MB-0003 envelope: any upgrade requiring production or test code changes → CRP
mission: MB-0003@1
continuity_pack: ase/missions/MB-0003/continuity/CP-MB-0003.md
resolution: RR-0002
created: 2026-12-08
---

# CRP-0002: System.CommandLine — stay on beta or upgrade to stable (code change required)

## Decision statement

`System.CommandLine` is pinned to `2.0.0-beta4.22272.1` (2022); stable releases now exist (2.0.16 on the 2.x line, 3.0.1 latest), but every stable upgrade requires rewriting the CLI parsing in `src/tools/CascadeEsdm.EventExtractor/Program.cs` — approve the code change and target version, or keep the beta pin?

## Minimal context

- **Relevant brief excerpts:** MB-0003 §1 objective "upgrade each to the latest stable (non-prerelease) release"; §4 gotcha "`System.CommandLine` is pinned to `2.0.0-beta4.22272.1`; the 2.x line has no stable release — record as prerelease-only exception if still true" (no longer true: 2.0.7–2.0.16 and 3.0.x are stable); §7 must-escalate "Any production or test code change required by an upgrade → Tim Genge via CRP"; AC-1 allows skips only for license restriction, prerelease-only line, or no newer stable — none strictly applies now.
- **Constraints:** no production code changes without approved CRP; latest stable only; single commit set.
- **Impacted modules:** `src/tools/CascadeEsdm.EventExtractor` (Program.cs, 109 lines, top-level statements using `Option<T>`, `RootCommand`, `SetHandler`, `InvokeAsync`). Tests (`CascadeEsdm.EventExtractor.Tests`) do not touch the CLI surface — they test `ExtractorOptions` and generation directly.

## Options and trade-offs

### Option A: Upgrade to 3.0.1 (latest stable) and rewrite Program.cs

- **What:** Bump to `3.0.1`; port `Program.cs` to the current System.CommandLine API (option types, `SetHandler`/`InvokeAsync` signatures changed since beta4).
- **Pros:** Fully satisfies AC-1; removes the stale 2022 beta pin; CLI is a shipped tool (`CascadeEsdm.EventExtractor` is packed).
- **Cons:** Production code change (the CRP trigger); 3.0 is a newer API generation — porting effort uncertain until attempted; behavioral risk to the extractor CLI invocation contract (argument names must stay identical: `--source-root`, `--output-dir`, `--root-namespace`, `--assembly-name`, `--overwrite`).
- **Risk / cost / timeline:** Medium — confined to one file plus verification that the CLI still parses the same args (EventExtractor.Tests don't cover it; manual smoke test needed).
- **Blast radius:** EventExtractor CLI only; downstream MSBuild targets that invoke it (check `CascadeEventsEnabled` targets) must keep working.
- **Rollback:** Revert the csproj + Program.cs changes; pin returns to beta4.

### Option B: Upgrade to 2.0.16 (latest 2.x stable)

- **What:** Bump to `2.0.16`, the last stable on the current major line; still requires Program.cs porting (beta4→2.0.0 GA broke API), but smaller conceptual jump than 3.x.
- **Pros:** Stable, smaller delta from the pinned line; satisfies "latest stable within current major" interpretation.
- **Cons:** Still a code change; not the latest stable overall (3.0.1 exists) → AC-1 needs a recorded exception ("newer major deferred").
- **Risk / cost / timeline:** Medium-low; same file, likely smaller port.
- **Blast radius:** Same as A.
- **Rollback:** Same as A.

### Option C: Keep `2.0.0-beta4.22272.1` and record exception

- **What:** No change; record skip reason "stable upgrade requires CLI rewrite — deferred to follow-up" in the Merge-Readiness Pack.
- **Pros:** Zero risk, zero code change; unblocks the rest of the mission now.
- **Cons:** AC-1 technically unmet for this package; a 2022 beta remains shipped; the recorded skip reason doesn't match AC-1's enumerated categories — needs explicit human acceptance.
- **Risk / cost / timeline:** None now; tech debt remains.
- **Blast radius:** None.
- **Rollback:** n/a.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| nuget.org flat container | benchmark | Stable versions: 2.0.7–2.0.16, 3.0.0, 3.0.1; latest stable = 3.0.1 | `api.nuget.org/v3-flatcontainer/system.commandline/index.json` |
| API surface in use | estimate | Single file, ~5 options + RootCommand + SetHandler + InvokeAsync; no test coverage of CLI parsing | `src/tools/CascadeEsdm.EventExtractor/Program.cs` |
| Test coverage | test | `CascadeEsdm.EventExtractor.Tests` (100 tests) covers options/scanning/generation, not Program.cs | `tests/CascadeEsdm.EventExtractor.Tests/` |

## Blast radius and rollback

- **What can break:** EventExtractor CLI argument parsing/invocation (used by `CascadeEventsEnabled` MSBuild integration); nothing else references System.CommandLine.
- **Who is affected:** Repo consumers running the extractor tool; CI pack path includes EventExtractor.csproj.
- **Rollback plan:** Option C state is the current state — any approved upgrade reverts cleanly via git.

## Recommendation and question

- **Recommended:** Option A (3.0.1 + Program.cs port) if the CLI rewrite is acceptable in this mission; otherwise Option C with the exception recorded — Option B sits awkwardly between "latest stable" and "minimal change".
- **Question:** Approve upgrading System.CommandLine to 3.0.1 with the required Program.cs rewrite (Option A), to 2.0.16 (Option B), or keep the beta pin with a recorded exception (Option C)?

## Follow-up

<!-- Replies that were not decisions, and revisions made in response. -->
