---
id: MB-0004
title: Drop net8.0 target from ReadModel and upgrade held-back packages
version: 2
status: approved
owner: Tim Genge
approver: Tim Genge
approved: 2026-12-08
risk_tier: high          # high: breaking change to shipped package compatibility surface (net8.0 asset removed); C-4 required
mentorship: ase/missions/MB-0004/mentorship/MP-MB-0004.md
mentorship_packs:
  - MP-cascade-core@2
runbook: WR-cascade-dotnet@3
mission_runbook: none
continuity_pack: ase/missions/MB-0004/continuity/CP-MB-0004.md
resolutions: []
created: 2026-12-08
---

# MB-0004: Drop net8.0 target from ReadModel and upgrade held-back packages

## 1. Goal and intent [core]

- **Objective:** Remove the `net8.0` target from `CascadeEsdm.ReadModel` so the package ships `net10.0` only, then upgrade the NuGet packages that MB-0003 held back solely because of that target: `Microsoft.Extensions.*` to the latest 11.x stable, `System.Text.Json` to the latest stable, and `AutoMapper` to `17.x`. Verify the result with the full build/test/pack pipeline and update docs per R-8.
- **User value:** removes an end-of-support-adjacent target, unblocks the latest stable package lines deferred by MB-0003, and keeps the shipped dependency graph current.
- **Non-goals:**
  - No changes to `netstandard2.1` or `net10.0` targets elsewhere; no new TFMs added anywhere.
  - No `System.CommandLine` 3.x upgrade — deferred for API-generation reasons (RR-0002), unrelated to net8.0.
  - No `NSubstitute` or `FluentAssertions` changes — held for AutoFixture constraint and commercial licensing respectively.
  - No package publishing, version bumps of shipped packages, or CI workflow changes.
  - No restructuring into `Directory.Packages.props`.
- **Non-negotiable constraints:**
  - `CascadeEsdm.ReadModel` ships `net10.0` only — the net8.0 asset removal is a deliberate, human-approved breaking change for .NET 8 consumers.
  - Every upgraded package must still provide compatible assets for every TFM of every project that references it — critically `netstandard2.1` for `src/infrastructure/` packages and the root `Directory.Build.props` STJ pin. An upgrade that lacks a `netstandard2.1` asset is held at the newest compatible version and recorded, not forced.
  - `UseProjectReferences`/`$(CascadeVersion)` dual-reference pattern holds for every touched csproj (MP-cascade-core@2#R-7).
  - Any upgrade requiring production or test code changes stops that package and raises a Consultation Request Pack before code is touched.
  - No new build warnings of any kind; total warning count must not increase.
  - `netstandard2.1` compatibility preserved per MP-cascade-core@2#R-3.

## 2. Conceptual plan [core]

- **Strategy:** First remove `net8.0` from `CascadeEsdm.ReadModel.csproj` and verify C-1/C-2 stay green — this alone unblocks the package upgrades. Then re-run the MB-0003 hold analysis for the three held package groups: bump `Microsoft.Extensions.*` (DI.Abstractions, Hosting.Abstractions, Hosting, DependencyInjection, Logging.Abstractions, Options) to latest 11.x stable, `System.Text.Json` (netstandard2.1 pin in root `Directory.Build.props`) to latest stable, and `AutoMapper` to latest 17.x stable. For each group, verify per-TFM package assets before editing, build, and test; escalate via CRP if code changes are needed (AutoMapper 17 in particular may require a port like RR-0003 did for v15+). Finish with C-3/C-4 and the R-8 docs pass.
- **Checkpoints:**
  1. `net8.0` removed; `CascadeEsdm.ReadModel` builds `net10.0`-only; C-1/C-2 green.
  2. Asset check complete: latest stable of each held package confirmed to support `net10.0` and `netstandard2.1` (where applicable); holds recorded with reasons.
  3. All approved version edits applied; `dotnet build --configuration Release` (C-1) green with no new warnings.
  4. `dotnet test --configuration Release --no-build` (C-2) green including Docker-backed functional tests.
  5. `./build-local.ps1 -SkipTests` (C-3) and `./build-local.ps1` (C-4) green; ReadModel nupkg contains a single `net10.0` asset group.
  6. Docs updated per R-8; evidence captured for Merge-Readiness Pack.
- **Slow-mode triggers / decision boundaries:**
  - Any upgrade requiring production or test code changes → stop that package, raise CRP (`ase-consultation-request`), continue with unaffected packages only if safe.
  - Latest stable lacks a `netstandard2.1` (or required TFM) asset → hold at newest compatible version, record reason.
  - Removing net8.0 surfaces a compile break in ReadModel code that only manifested on that TFM → fix is in scope only if trivially TFM-conditional; otherwise CRP.
  - Package license found restrictive/commercial on the new version → skip, record, continue.
  - Exact version selection and bump grouping/order → agent decides, records in Continuity Pack.

## 3. Success criteria [core]

- **In scope:** `src/read/CascadeEsdm.ReadModel/CascadeEsdm.ReadModel.csproj`; `Directory.Build.props` (STJ pin); csproj files referencing `Microsoft.Extensions.*` or `AutoMapper` (ReadModel, WriteModel, SharedKernel, Storage.CosmosDb, Storage.Azure, DistributedLocks, WriteModel.Tests, SharedKernel.UnitTests); `.cs` files only where an approved CRP permits; `docs/` and governance docs per R-8.
- **Out of scope:** other TFMs, `build-local.ps1` logic, CI workflows, internal `CascadeEsdm.*` versions, `System.CommandLine`/`NSubstitute`/`FluentAssertions`, package publishing.
- **Acceptance properties:**
  - AC-1: No `net8.0` target remains anywhere in the repo; `CascadeEsdm.ReadModel` targets `net10.0` only.
  - AC-2: `Microsoft.Extensions.*` packages referenced by shipped/test projects are at the latest stable 11.x release, or each hold has a recorded reason (missing TFM asset, license, constraint).
  - AC-3: `System.Text.Json` (netstandard2.1 pin) is at the latest stable release compatible with `netstandard2.1`, or a recorded hold.
  - AC-4: `AutoMapper` is at the latest stable release (17.x line), or a recorded hold/CRP-deferred decision.
  - AC-5: `dotnet build --configuration Release` passes on a clean restore with zero new warnings vs the MB-0003 baseline (25 CS* warnings, 0 NU*).
  - AC-6: `dotnet test --configuration Release --no-build` passes, including testcontainer-backed functional tests (Docker available).
  - AC-7: `./build-local.ps1 -SkipTests` and `./build-local.ps1` both pass, including the `UseProjectReferences=false` pack path; the packed `CascadeEsdm.ReadModel` nupkg contains only a `net10.0` target.
  - AC-8: Docs updated per R-8: `docs/constitution/MP-cascade-core.md` tech-stack line and `docs/runbooks/WR-cascade-dotnet.md` entry-gate TFM mention reflect the ReadModel exception (repo default remains `netstandard2.1;net10.0`); any other stale TFM/package-version references fixed.
  - AC-9: Zero NU190x vulnerability warnings after the upgrades (`dotnet list package --vulnerable --include-transitive` clean).
- **Preconditions:** MB-0003 merged state is the baseline (build green, 559 tests passing, 0 NU* warnings); Docker running for functional tests.
- **Postconditions:** ReadModel ships net10.0-only; held packages at latest compatible stable; build, full test suite, and pack pipeline green; docs current; evidence trail complete.
- **Budgets:** none specified.

## 4. Curated context [core]

- **Key files / modules:**
  - `src/read/CascadeEsdm.ReadModel/CascadeEsdm.ReadModel.csproj` (the only `net8.0` target in the repo; also holds AutoMapper + DI.Abstractions refs)
  - `Directory.Build.props` (default `netstandard2.1;net10.0`; netstandard2.1-only STJ/Annotations pins)
  - `src/infrastructure/Directory.Build.props` (`netstandard2.1`-only override — infra packages have NO net10.0 asset)
  - `tests/Directory.Build.props` (`net10.0`-only)
  - csproj files with held `Microsoft.Extensions.*@10.0.16`: `src/write/CascadeEsdm.WriteModel`, `src/shared/CascadeEsdm.SharedKernel`, `src/infrastructure/CascadeEsdm.Storage.CosmosDb`, `src/infrastructure/CascadeEsdm.Storage.Azure`, `src/infrastructure/CascadeEsdm.DistributedLocks`, `tests/CascadeEsdm.WriteModel.Tests`, `tests/CascadeEsdm.SharedKernel.UnitTests`
  - `build-local.ps1`, `.github/workflows/` (reference only)
  - `ase/missions/MB-0003/` (CP-MB-0003 inventory, RR-0002/RR-0003/RR-0004, MRP-0003 dead ends — the held-back list and reasons)
- **Architectural boundaries:** TFM change alters the shipped compatibility surface of `CascadeEsdm.ReadModel` only; package upgrades touch the dependency graph of every shipped NuGet package that references them.
- **Known gotchas:**
  - `src/infrastructure/` projects target `netstandard2.1` ONLY — a package version without a netstandard2.x asset cannot be adopted there even though net8.0 is gone.
  - AutoMapper 17.x may require API porting (v15+ already required `MapperConfiguration` ctor changes per RR-0003); check release notes before bumping.
  - `Microsoft.Extensions.*` 11.x and STJ 11.x asset coverage for `netstandard2.1` must be verified per package — MB-0003 held them at 10.0.16 for net8.0 reasons, but netstandard2.1 is a separate constraint.
  - `System.Text.Json` pin in root props is conditioned on `TargetFramework == 'netstandard2.1'` — it serves every shipped package's downlevel asset.
  - ReadModel.Tests targets `net10.0` only; nothing in-repo consumes the net8.0 asset — the removal is purely a packaging/consumer-compat decision.
  - Baseline warnings post-MB-0003: 25 CS* first-party warnings, 0 NU*.
- **Mentorship Packs in scope:** `ase/missions/MB-0004/mentorship/MP-MB-0004.md` (sources: MP-cascade-core@2)
- **Domains / change classes:** packaging, dependency-management; dependency-upgrade, target-framework-change
- **Mentorship rules relied on:** MP-cascade-core@2#R-1, R-3, R-6, R-7, R-8, R-9 (invariants); R-2, R-4, R-5 not binding unless a CRP-approved code change touches domain contracts/serialization/tests
- **Workflow Runbook entry point:** WR-cascade-dotnet@2
- **Examples to follow:** MB-0003 (same package-graph blast radius, held-back analysis in CP-MB-0003, CRP/RR pattern for forced code changes); RR-0003 (AutoMapper port precedent).
- **Data model notes:** n/a — version strings and one TFM element.
- **Resuming from:** n/a

## 5. Implementation guidance [extend]

- **Preferred patterns:** bump `Version="x.y.z"` in place; group related packages (`Microsoft.Extensions.*` as one group, STJ separately, AutoMapper separately) into reviewable commits; verify package assets on nuget.org/nuspec before each bump.
- **Areas to avoid:** do not add `netstandard2.x` to ReadModel as a replacement downlevel target; do not touch `GeneratePackageOnBuild`, symbols, or packaging metadata; do not modify `build-local.ps1`'s project list (ReadModel is already listed).
- **Do-not-touch APIs:** `.cs` files absent an approved CRP; TFMs of projects other than ReadModel; CI workflow files.
- **Compatibility constraints:** every adopted version must have assets for `netstandard2.1` (infra + STJ pin consumers) and `net10.0` (ReadModel, tests, tools); test-only packages may be less constrained but still verified.
- **Security constraints:** license check on nuget.org before each bump (AutoMapper dual-license already accepted at 16.3.0 per RR-0003 — confirm 17.x terms); no secrets.

## 6. Validation plan and evidence obligation [core]

| Acceptance property | Check method | Required evidence |
|---|---|---|
| AC-1 | `grep -r "net8.0" --include=*.csproj --include=*.props --include=*.slnx .` returns nothing; inspect ReadModel.csproj | Grep output + csproj excerpt in Continuity Pack |
| AC-2 | Compare csproj versions vs nuget.org latest stable 11.x; record holds | Version mapping table in Continuity/Merge-Readiness Pack |
| AC-3 | Same for STJ pin vs latest stable with netstandard2.1 asset | Version + nuspec TFM evidence |
| AC-4 | Same for AutoMapper vs latest stable | Version + license/TFM evidence; CRP/RR refs if code changed |
| AC-5 | `dotnet build --configuration Release` (C-1) on clean restore | Command + outcome; warning census vs 25-warning baseline |
| AC-6 | `dotnet test --configuration Release --no-build` (C-2) | Test counts/results; Docker confirmed for functional tests |
| AC-7 | `./build-local.ps1 -SkipTests` (C-3), `./build-local.ps1` (C-4); inspect `artifacts/CascadeEsdm.ReadModel*.nupkg` | Command + outcome; nupkg TFM listing |
| AC-8 | Diff of docs/governance files | Diff showing updated TFM/package references |
| AC-9 | `dotnet list package --vulnerable --include-transitive`; build log grep `NU190` | Clean output / zero matches |

- **Required checks / test tiers:** WR-cascade-dotnet C-1, C-2, C-3 at S-3 (csproj/TFM changes); C-4 at S-4 (high risk tier). R-8 docs check at S-4.

## 7. Autonomy envelope [core]

- **Allowed decisions:**
  - Exact latest-stable version selected per package (verified against nuget.org assets for required TFMs).
  - Grouping/order of version bumps and commit boundaries within the change set.
  - Recording hold rationale for missing-TFM-asset, license, or constraint cases (hold at newest compatible version).
  - Doc wording for the ReadModel TFM exception (MP-cascade-core, WR-cascade-dotnet) as long as the repo-default statement stays accurate.
  - Removing now-dead `#if NET8_0` / `NET8_0_OR_GREATER` conditional code in ReadModel if the TFM removal makes it unreachable — recorded in Continuity Pack.
- **Must escalate** (decision → target role):
  - Any production or test code change required by an upgrade or the TFM removal → Tim Genge via CRP
  - Persisted/wire format or serialization behavior change implied by an upgrade → Tim Genge (T-1)
  - Public package API/namespace change beyond version strings → Tim Genge (T-2)
  - New external NuGet dependency becomes necessary → Tim Genge (T-3)
  - Scope/touch-set/AC changes, or an upgrade that cannot satisfy TFM-asset constraints → Tim Genge (T-4)
  - Security-relevant change (auth, claims, tenant handling) → Tim Genge (T-5)
- **Forbidden actions:** code changes without an approved CRP; adding `netstandard2.x` or any new TFM to ReadModel; publishing packages; force-push/history rewrite; committing secrets; upgrading `System.CommandLine`, `NSubstitute`, or `FluentAssertions`.
- **Stop conditions:** any T-n trigger; CRP unanswered; tests cannot be made green after reasonable fix attempts within the envelope.
- **Consult triggers:** WR-cascade-dotnet T-1 through T-5, plus the mission-specific code-change CRP trigger above.
- **Acceptable risk thresholds:** brief risk tier `high` — all T-n triggers are blocking; version selection and hold decisions within stated constraints may be made and recorded in the Continuity Pack.

## 8. Version management [extend]

Clarifications land as deltas linked to a Resolution Record. This file is the rolled-up canonical brief.

| Version | Date | Change | Resolution Record |
|---|---|---|---|
| 1 | 2026-12-08 | Initial | — |
| 1 | 2026-12-08 | Status `draft` → `approved` on human instruction "I approve MB-0004" | — |
| 2 | 2026-12-08 | `runbook:` pointer synced to WR-cascade-dotnet@3 after governance doc version bump (MB-0004 R-8 docs pass); no scope/envelope change | — |
