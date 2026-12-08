---
id: CRP-0004
title: Cosmos DB SDK needs Newtonsoft.Json at runtime — new explicit dependency required
status: resolved
owner: Devin (agent/session)
target_role: Tim Genge
risk_tier: medium
urgency: blocking
trigger: WR-cascade-dotnet T-3 — new external NuGet dependency becomes necessary
mission: MB-0003@1
continuity_pack: ase/missions/MB-0003/continuity/CP-MB-0003.md
resolution: RR-0004
created: 2026-12-08
---

# CRP-0004: Cosmos DB SDK needs Newtonsoft.Json at runtime — new explicit dependency required

## Decision statement

Upgrading `Microsoft.NET.Test.Sdk` 17.8.0 → 18.13.0 removed the transitive `Newtonsoft.Json` supply (via `Microsoft.TestPlatform.TestHost`) that `Microsoft.Azure.Cosmos` has always needed at runtime — approve adding an explicit `Newtonsoft.Json` reference, or choose an alternative.

## Minimal context

- **Relevant brief excerpts:** MB-0003 §7 must-escalate "New external NuGet dependency becomes necessary → Tim Genge (T-3)"; non-goal "No new external NuGet dependencies"; §7 allowed decision covers "Pinning a transitive vulnerable package … treat as T-3 consult first since it adds a reference" (same principle).
- **Constraints:** no new external packages without decision; functional tests must run (Docker available); version-string edits preferred.
- **Impacted modules:** `src/infrastructure/CascadeEsdm.Storage.CosmosDb` (shipped package), `tests/CascadeEsdm.WriteModel.Tests` (19 functional test failures: `FileNotFoundException: Newtonsoft.Json, Version=10.0.0.0` from `Microsoft.Azure.Cosmos.DocumentClient..ctor`).

## Options and trade-offs

### Option A: Add `Newtonsoft.Json` 13.0.4 to `CascadeEsdm.Storage.CosmosDb.csproj`

- **What:** Explicit `PackageReference` in the shipped CosmosDb project; flows transitively to all consumers, fixing the latent runtime dependency for package consumers too (the SDK's `CheckNewtonsoftJsonPresence` build check fires in every consumer project — it exists identically in Cosmos 3.57 and 3.64).
- **Pros:** Correct fix — the package genuinely requires Newtonsoft at runtime; fixes tests AND real consumers; single reference point.
- **Cons:** New external `PackageReference` in shipped package nuspec (dependency-graph change, R-1 unaffected — still no implementation deps beyond Azure SDK); Newtonsoft.Json is a large dependency surface.
- **Risk / cost / timeline:** Low risk, one line; Newtonsoft.Json 13.0.4 is MIT, latest stable, no known vulnerabilities.
- **Blast radius:** `CascadeEsdm.Storage.CosmosDb` nuspec gains a dependency; all consumers get Newtonsoft.Json transitively.
- **Rollback:** Remove the reference; tests fail again on Cosmos paths.

### Option B: Add `Newtonsoft.Json` only to `tests/CascadeEsdm.WriteModel.Tests.csproj`

- **What:** Test-project-only reference; shipped package unchanged.
- **Pros:** Minimal blast radius; unblocks C-2 now.
- **Cons:** Leaves the latent consumer-facing issue (any NuGet consumer of `CascadeEsdm.Storage.CosmosDb` without Newtonsoft hits the same build check/runtime failure — this predates the mission but remains); inconsistent with how the SDK intends the check to be satisfied.
- **Risk / cost / timeline:** Low; one line in test csproj.
- **Blast radius:** Test project only.
- **Rollback:** Remove reference.

### Option C: Revert `Microsoft.NET.Test.Sdk` to 17.14.2 (latest 17.x)

- **What:** Stay on the 17.x line whose `Microsoft.TestPlatform.TestHost` still depends on Newtonsoft.Json 13.0.1.
- **Pros:** No new references; tests pass via the same accidental transitive supply as baseline.
- **Cons:** Test.Sdk not at latest stable (AC-1 exception needed); keeps relying on a transitive accident — any future TestHost change re-breaks; does not fix the consumer-facing latent issue.
- **Risk / cost / timeline:** Low effort; recurring fragility.
- **Blast radius:** Test infrastructure only.
- **Rollback:** n/a within option.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| `dotnet test` after upgrades | test | 19/263 WriteModel.Tests functional failures, all `FileNotFoundException: Newtonsoft.Json, Version=10.0.0.0` at `CosmosClient..ctor` | session output |
| Baseline assets vs current | test | Baseline `project.assets.json`: `Newtonsoft.Json/13.0.1` present via `Microsoft.TestPlatform.TestHost/17.8.0`; absent after Test.Sdk 18.13.0 | baseline worktree restore |
| Cosmos SDK targets (3.57.0 & 3.64.0) | estimate | Identical `CheckNewtonsoftJsonPresence` target in both — requirement predates upgrade; bypass property only silences the check, not the runtime need | nupkg `buildTransitive` inspection |
| Repo Newtonsoft usage | test | Zero `.cs` files reference Newtonsoft; `CosmosJsonNetSerializer` is System.Text.Json-based (name is historical) | grep |

## Blast radius and rollback

- **What can break:** Option A adds a transitive dependency to all CosmosDb consumers (additive, low risk). Options B/C leave latent issues.
- **Who is affected:** `CascadeEsdm.Storage.CosmosDb` NuGet consumers; WriteModel.Tests functional suite.
- **Rollback plan:** All options revert via git; Option A additionally removes a nuspec dependency.

## Recommendation and question

- **Recommended:** Option A — the SDK genuinely requires Newtonsoft.Json at runtime; declaring it on the CosmosDb project fixes tests and real consumers in one place, and removes the accidental reliance on Test.Sdk transitives.
- **Question:** Approve adding `Newtonsoft.Json` 13.0.4 to `CascadeEsdm.Storage.CosmosDb` (Option A), scope it to the test project only (Option B), or hold `Microsoft.NET.Test.Sdk` at 17.14.2 (Option C)?

## Follow-up

<!-- Replies that were not decisions, and revisions made in response. -->
