---
id: CRP-0001
title: Explicit vs transitive CascadeEsdm.Contracts references downstream
status: resolved
owner: Devin (agent/session)
target_role: Tim Genge
risk_tier: high
urgency: blocking
trigger: MB-0001 envelope: dependency-declaration convention not specified in brief
mission: MB-0001@1
continuity_pack: ase/missions/MB-0001/continuity/CP-MB-0001.md
resolution: RR-0001
created: 2026-12-08
---

# CRP-0001: Explicit vs transitive CascadeEsdm.Contracts references downstream

## Decision statement

Should packages that consume `CascadeEsdm.Contracts` types declare an explicit `ProjectReference`/`PackageReference` to it, or rely on transitive flow through `CascadeEsdm.SharedKernel.Abstractions`?

## Minimal context

- **Relevant brief excerpts:** MB-0001 §1 non-negotiables require the R-7 dual-reference pattern "for every touched csproj" but do not state whether a package must declare a reference for every assembly whose types it uses directly, or only for its immediate layer dependency. §5 "Areas to avoid" says "do not add Contracts references to projects that don't need them" — ambiguous for projects that use Contracts types but reach them transitively.
- **Constraints:** R-7 dual `ProjectReference`/`PackageReference` (`$(CascadeVersion)`) pattern must hold for whatever references are declared; Contracts must remain a leaf (zero in-repo references).
- **Impacted modules:** `CascadeEsdm.WriteModel.Abstractions`, `CascadeEsdm.ReadModel.Abstractions` (both use Contracts types directly in public API surfaces); transitively all impl and test projects.

## Options and trade-offs

### Option A: Declare explicit Contracts references wherever types are used directly

- **What:** Add `CascadeEsdm.Contracts` ProjectReference/PackageReference to every csproj whose sources import `CascadeEsdm.Contracts.*` (~13 projects).
- **Pros:** nuspec metadata reflects the true dependency graph; immune to intermediate packages dropping the transitive edge.
- **Cons:** Noise — every package in the nest tree declares every ancestor it touches; diverges from the repo's existing convention (impl packages already rely on transitive flow for `SharedKernel.Abstractions`).
- **Risk / cost / timeline:** Low risk, mechanical churn across ~13 csproj files; small.
- **Blast radius:** All csproj files; nuspec dependency lists grow.
- **Rollback:** Revert csproj edits; transitive flow still works.

### Option B: Transitive flow — declare Contracts only at SharedKernel.Abstractions

- **What:** Keep `CascadeEsdm.Contracts` referenced explicitly only by `CascadeEsdm.SharedKernel.Abstractions`; all downstream packages (including both Abstractions packages) obtain it transitively.
- **Pros:** Minimal graph, matches existing repo convention, no per-package bookkeeping as the tree grows.
- **Cons:** nuspec metadata shows only the immediate dependency; a future change to SharedKernel.Abstractions could silently break downstream compiles.
- **Risk / cost / timeline:** Low risk; zero further work.
- **Blast radius:** Dependency metadata only; compile/runtime behavior identical (verified).
- **Rollback:** Add explicit references later if a concrete failure appears.

## Evidence bundle

| Evidence | Type | Result | Pointer |
|---|---|---|---|
| `dotnet build` slnx after reverting explicit refs | test | 0 errors — transitive ProjectReference flow resolves Contracts | session output |
| `./build-local.ps1 -SkipTests` (package-refs/CI mode) | test | All 9 packages pack; nuspecs confirm Contracts declared only by SharedKernel.Abstractions | `artifacts/*.nupkg` nuspec inspection |
| `dotnet test` slnx | test | 518/518 passed after the change | session output |
| Repo convention audit | estimate | Impl packages (e.g. WriteModel) already use `IAggregateRoot` etc. via transitive `SharedKernel.Abstractions` without declaring it | csproj inspection |

## Blast radius and rollback

- **What can break:** Only if an intermediate package stops depending on Contracts — compile errors would surface immediately at restore/build, not silently at runtime.
- **Who is affected:** Package consumers see a flatter nuspec graph; no behavioral change.
- **Rollback plan:** Option A remains available as a mechanical follow-up if a real failure appears.

## Recommendation and question

- **Recommended:** Option B, because it matches the established repo convention and keeps the dependency graph minimal; the failure mode is loud (build-time), not silent.
- **Question:** Approve Option B — Contracts declared explicitly only at `SharedKernel.Abstractions`, transitive flow accepted downstream — and record it as the convention for this repo?

## Follow-up

- Raised retrospectively during post-implementation review (2026-12-08 session): the question surfaced while reviewing the csproj graph after S-3 verification. The human decided Option B in the same exchange; this pack and RR-0001 were authored after the fact to close the loop per `ase-resolution-record` workflow.
