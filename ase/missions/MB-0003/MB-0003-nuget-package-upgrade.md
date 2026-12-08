---
id: MB-0003
title: NuGet package upgrade — all dependencies to latest stable
version: 2
status: approved
owner: Tim Genge
approver: Tim Genge
approved: 2026-12-08
risk_tier: medium       # medium: package/dependency graph change across all csproj/props; C-3 required
mentorship: ase/missions/MB-0003/mentorship/MP-MB-0003.md
mentorship_packs:
  - MP-cascade-core@2
runbook: WR-cascade-dotnet@2
mission_runbook: none
continuity_pack: ase/missions/MB-0003/continuity/CP-MB-0003.md
resolutions: [RR-0002, RR-0003, RR-0004]
created: 2026-12-08
---

# MB-0003: NuGet package upgrade — all dependencies to latest stable

## 1. Goal and intent [core]

- **Objective:** Review every external NuGet `PackageReference` in the repo and upgrade each to the latest stable (non-prerelease) release, skipping packages whose current line carries restrictive or commercial licensing. Eliminate all vulnerability warnings and all package-related build warnings resolvable by the upgrades. Verify the result with the full build and test suite, delivered as a single PR/commit set.
- **User value:** dependencies are current and supported, reducing compatibility and vulnerability debt across all shipped packages and test projects.
- **Non-goals:**
  - No production code changes — if an upgrade requires code changes, raise a Consultation Request Pack and wait for a decision (human direction at drafting). *Amended by RR-0002 (Program.cs port for System.CommandLine 2.0.16) and RR-0003 (MapperConfiguration call-site port for AutoMapper 16.3.0).*
  - No new external NuGet dependencies (T-3 applies if one becomes necessary). *Amended by RR-0004: Newtonsoft.Json 13.0.4 approved for CascadeEsdm.Storage.CosmosDb only.*
  - No FluentAssertions upgrade — it is now commercially licensed; it stays at `6.12.0` (human direction at drafting).
  - No upgrade of internal `CascadeEsdm.*` package references — they are versioned via `$(CascadeVersion)`; the two hardcoded `1.0.116` references in `tests/CascadeEsdm.OtherTestDomain*/` are investigated but not bumped without a decision.
  - No target-framework changes (`netstandard2.1;net10.0` stays), no SDK pinning changes, no CI workflow changes, no package publishing or version bumps of shipped packages.
  - No consolidation into `Directory.Packages.props` or other build-system restructuring.
- **Non-negotiable constraints:**
  - Latest stable only; prerelease versions are not adopted unless no stable line exists for that package (record the exception).
  - Every package's license is checked on nuget.org before bumping; restrictive/commercial licenses are skipped and recorded.
  - Package-by-package review: each package (or tightly-coupled group) is evaluated and recorded before the next, so a bad bump is isolated.
  - `netstandard2.1` compatibility preserved in shipped code (MP-cascade-core@2#R-3); an upgrade that breaks the `netstandard2.1` target is a stop-and-consult, not a silent retarget.
  - `UseProjectReferences`/`$(CascadeVersion)` dual-reference pattern holds for every touched csproj (MP-cascade-core@2#R-7).
  - Functional/integration tests use testcontainers and require Docker; they must run, not be skipped, for C-2.
  - Upgrades must not introduce new build warnings of any kind; total warning count must strictly decrease.

## 2. Conceptual plan [core]

- **Strategy:** Enumerate all external `PackageReference`s across `src/`, `tests/`, and the three `Directory.Build.props` files; build an inventory table (package, current version, latest stable, license, action). Apply upgrades in small reviewable groups ordered by risk (test tooling first, leaf infrastructure next, shared kernel/write/read contracts last), building and testing after each group so failures attribute to a small set. For each package whose upgrade needs code changes, opens a CRP before touching code. Finish with the runbook check ladder including C-3/C-4 because csproj/packaging files change.
- **Checkpoints:**
  1. Inventory complete: every external reference listed with latest stable version and license; skips justified.
  2. All approved version edits applied; `dotnet build --configuration Release` (C-1) green.
  3. `dotnet test --configuration Release --no-build` (C-2) green including Docker-backed functional tests; `./build-local.ps1 -SkipTests` (C-3) green.
  4. `./build-local.ps1` (C-4) green; version mapping and skip rationale captured for the Merge-Readiness Pack.
- **Slow-mode triggers / decision boundaries:**
  - Any upgrade requiring production or test code changes → stop that package, raise CRP (`ase-consultation-request`), continue with unaffected packages only if safe.
  - License found to be restrictive/commercial on the new version → skip, record, continue.
  - Upgrade breaks `netstandard2.1` target or the `UseProjectReferences=false` path → stop, CRP (T-1-adjacent packaging risk / T-4).
  - Latest stable is more than one major ahead and migration guidance is non-trivial → flag in CRP rather than guessing.
  - Exact grouping/order of version bumps → agent decides, records in Continuity Pack.

## 3. Success criteria [core]

- **In scope:** all `*.csproj` under `src/` and `tests/`; `Directory.Build.props`, `src/infrastructure/Directory.Build.props`, `tests/Directory.Build.props`; version-string edits only.
- **Out of scope:** `.cs` source files (unless a CRP approves a change), CI workflows, `build-local.ps1` logic, docs content (only if R-8 requires version mentions), internal `CascadeEsdm.*` versions.
- **Acceptance properties:**
  - AC-1: Every external `PackageReference` in the repo is at its latest stable release, or has a recorded skip reason (license restriction, prerelease-only line, or no newer stable).
  - AC-2: `FluentAssertions` remains at `6.12.0`.
  - AC-3: No new external `PackageReference` was added; internal `CascadeEsdm.*` package versions unchanged.
  - AC-4: `dotnet build --configuration Release` passes on a clean restore.
  - AC-5: `dotnet test --configuration Release --no-build` passes, including testcontainer-backed functional tests (Docker available).
  - AC-6: `./build-local.ps1 -SkipTests` and `./build-local.ps1` both pass, including the `UseProjectReferences=false` pack path.
  - AC-7: An old→new version mapping with license notes for every bumped package is recorded as evidence in the Continuity/Merge-Readiness Packs.
  - AC-8: Zero vulnerability warnings: `dotnet list package --vulnerable --include-transitive` reports no vulnerable packages and the build emits no NU190x warnings. Baseline: AutoMapper 13.0.1 (3 high-severity advisories, direct in `CascadeEsdm.ReadModel` + transitive in `CascadeEsdm.ReadModel.Tests`) and SSH.NET 2025.1.0 (2 high-severity advisories, transitive in `CascadeEsdm.WriteModel.Tests`).
  - AC-9: All package-related (NU*) build warnings are resolved or individually recorded with justification — target is 100% elimination, not a percentage. Baseline: 44 NU* occurrences (38 NU1903 + 6 NU1504 duplicate `xunit.runner.visualstudio` in `CascadeEsdm.ReadModel.Tests.csproj`, removable by deleting the duplicate reference). Any NU* warning that survives must be explained in the Merge-Readiness Pack.
- **Preconditions:** baseline `dotnet build` and `dotnet test` green on the current checkout; Docker running for functional tests.
- **Postconditions:** all dependencies current per policy; build and full test suite green; single commit set/PR; evidence trail complete.
- **Budgets:** none specified.

## 4. Curated context [core]

- **Key files / modules:**
  - Root `Directory.Build.props` (multi-targeting, netstandard2.1-only package pins: `System.Text.Json` 8.0.5, `System.ComponentModel.Annotations` 5.0.0)
  - `tests/Directory.Build.props` (shared test packages: xunit, FluentAssertions, NSubstitute, AutoFixture, coverlet, Microsoft.NET.Test.Sdk)
  - `src/infrastructure/Directory.Build.props` (netstandard2.1-only override)
  - All `src/**/*.csproj` and `tests/**/*.csproj` (~24 projects)
  - `build-local.ps1`, `.github/workflows/pr-validation.yml` (reference only)
- **Architectural boundaries:** csproj/props edits touch the package/dependency graph of every shipped NuGet package — blast radius is repo-wide even though no `.cs` file changes.
- **Known gotchas:**
  - `FluentAssertions` 6.12.0 must not be upgraded (commercial license from v7+/v8 line) — human direction.
  - `System.CommandLine` is pinned to `2.0.0-beta4.22272.1`; the 2.x line has no stable release — record as prerelease-only exception if still true.
  - `tests/CascadeEsdm.OtherTestDomain/CascadeEsdm.OtherTestDomain.csproj` and `tests/CascadeEsdm.OtherTestDomain.Schema/CascadeEsdm.OtherTestDomain.Schema.csproj` contain hardcoded `CascadeEsdm.*` `PackageReference`s at `1.0.116` — investigate intent during S-1 (stale pin vs deliberate consumer-fixture simulation); do not bump without a recorded decision.
  - `Microsoft.Extensions.*` 10.x packages may not support `netstandard2.1`; projects multi-targeting `netstandard2.1;net10.0` could break on upgrade — verify per-project TFM before bumping.
  - `System.Text.Json` 8.0.5 is pinned only for `netstandard2.1`; newer STJ majors may lack netstandard2.1 assets — keep latest compatible if so and record.
  - `UseProjectReferences=false` path swaps internal `ProjectReference`s for `PackageReference`s with `$(CascadeVersion)`; C-3 must pass after edits.
  - Baseline build emits 47 warnings: 44 NU* (package-related) + ~50 CS* occurrences across TFMs (nullable CS86xx, obsolete CS0618 incl. first-party `ICommandExecutor<>` obsoletions, CS0219). CS* warnings are first-party and out of scope unless an upgrade adds new ones.
- **Mentorship Packs in scope:** `ase/missions/MB-0003/mentorship/MP-MB-0003.md` (sources: MP-cascade-core@2)
- **Domains / change classes:** packaging, dependency-management; dependency-upgrade
- **Mentorship rules relied on:** MP-cascade-core@2#R-1, R-3, R-6, R-7, R-8, R-9 (invariants); R-2, R-4 not binding (no domain contracts or serialization components touched); R-5 preference not load-bearing
- **Workflow Runbook entry point:** WR-cascade-dotnet@2
- **Examples to follow:** MB-0001 (Contracts extraction touched the same csproj/pack graph and ran C-3); `NUGET_PUBLISHING.md` for package identity conventions.
- **Data model notes:** n/a — version strings only.
- **Resuming from:** n/a

## 5. Implementation guidance [extend]

- **Preferred patterns:** bump `Version="x.y.z"` in place; group related packages (e.g. all `Microsoft.Extensions.*`, all `Testcontainers.*`, all `AutoFixture.*`) into single reviewable commits; keep `$(CascadeVersion)` references untouched.
- **Areas to avoid:** do not introduce `Directory.Packages.props` centralization; do not change `Version`/`CascadeVersion` properties; do not touch `GeneratePackageOnBuild`, symbols, or other packaging metadata.
- **Do-not-touch APIs:** all `.cs` files absent an approved CRP; TFM lists; CI workflow files.
- **Compatibility constraints:** `netstandard2.1` assets must exist for every package version adopted by `src/` projects; test-only packages may target `net10.0` freely.
- **Security constraints:** no secrets; license check is a compliance gate, not optional.

## 6. Validation plan and evidence obligation [core]

| Acceptance property | Check method | Required evidence |
|---|---|---|
| AC-1 | Inventory table diff vs nuget.org latest stable | Inventory table in Continuity Pack; grep of all `PackageReference` versions |
| AC-2 | Inspect `tests/Directory.Build.props` | File excerpt showing FluentAssertions 6.12.0 |
| AC-3 | Diff review of all csproj/props | Diff showing no added `PackageReference`, no internal version changes |
| AC-4 | `dotnet build --configuration Release` (C-1) | Command + outcome in Continuity Pack |
| AC-5 | `dotnet test --configuration Release --no-build` (C-2) | Test counts/results; Docker confirmed for functional tests |
| AC-6 | `./build-local.ps1 -SkipTests` (C-3) and `./build-local.ps1` (C-4) | Command + outcome; pack-order verification |
| AC-7 | Version mapping table | Old→new→license table in Merge-Readiness Pack |
| AC-8 | `dotnet list package --vulnerable --include-transitive`; build log grep for `NU190` | Clean output / zero matches; baseline table in Continuity Pack |
| AC-9 | Build log grep for `warning NU` after clean restore | Zero NU* warnings, or per-warning justification recorded; warning-count delta vs baseline (47) |

- **Required checks / test tiers:** WR-cascade-dotnet C-1, C-2, C-3 at S-3 (csproj/packaging files change); C-4 at S-4 per medium risk tier. R-8 docs check at S-4: verify `docs/` and `README.md`/`NUGET_PUBLISHING.md` contain no stale version references.

## 7. Autonomy envelope [core]

- **Allowed decisions:**
  - Exact latest-stable version selected per package (verified against nuget.org).
  - Grouping/order of version bumps and commit boundaries within the single PR/commit set.
  - Recording skip rationale for license/prerelease-only/no-newer-stable cases.
  - Whether the hardcoded `1.0.116` internal references are stale pins (align to `$(CascadeVersion)` per R-7) or deliberate — decided at S-1 and recorded; changing them is allowed only if clearly stale.
  - Removing the duplicate `xunit.runner.visualstudio` `PackageReference` in `CascadeEsdm.ReadModel.Tests.csproj` (fixes NU1504; csproj edit, no code change).
  - Pinning a transitive vulnerable package (e.g. SSH.NET) to a fixed version via an explicit `PackageReference` if no parent upgrade resolves it — treat as T-3 consult first since it adds a reference.
  - Internal refactors of props/csproj structure that preserve semantics (e.g. conditional groups) without adding packages.
- **Must escalate** (decision → target role):
  - Any production or test code change required by an upgrade → Tim Genge via CRP (mission-specific trigger, human direction at drafting)
  - Persisted/wire format or serialization behavior change implied by an upgrade → Tim Genge (T-1)
  - Public package API/namespace change beyond version strings → Tim Genge (T-2)
  - New external NuGet dependency becomes necessary → Tim Genge (T-3)
  - Scope/touch-set/AC changes, or an upgrade that cannot be made to fit `netstandard2.1`/`UseProjectReferences=false` constraints → Tim Genge (T-4)
  - Security-relevant change (auth, claims, tenant handling) → Tim Genge (T-5)
- **Forbidden actions:** code changes without an approved CRP; upgrading `FluentAssertions`; adding new external packages; TFM/SDK changes; package publishing or version bumps of shipped packages; force-push/history rewrite; committing secrets.
- **Stop conditions:** any T-n trigger; CRP unanswered; tests cannot be made green after reasonable fix attempts within the envelope.
- **Consult triggers:** WR-cascade-dotnet T-1 through T-5, plus the mission-specific code-change CRP trigger above.
- **Acceptable risk thresholds:** brief risk tier `medium` — medium-tier triggers are blocking; low-risk reversible decisions (version selection, grouping) may be made and recorded in the Continuity Pack.

## 8. Version management [extend]

Clarifications land as deltas linked to a Resolution Record. This file is the rolled-up canonical brief.

| Version | Date | Change | Resolution Record |
|---|---|---|---|
| 1 | 2026-12-08 | Initial (incl. AC-8/AC-9 vulnerability + NU* warning elimination, baseline measured) | — |
| 1 | 2026-12-08 | Status `draft` → `approved` on human instruction "Please approve the MB and commit" | — |
| 2 | 2026-12-08 | CRP-0002 resolved: System.CommandLine → 2.0.16 with Program.cs port (Option B; 3.0.1 deferred) | RR-0002 |
| 2 | 2026-12-08 | CRP-0003 resolved: AutoMapper → 16.3.0 under dual license (Option B; 17.0.0 deferred — no net8.0 asset); non-goal annotations added | RR-0003 |
| 2 | 2026-12-08 | CRP-0004 resolved: Newtonsoft.Json 13.0.4 added to Storage.CosmosDb (Option A, confirmed required by Cosmos 3.64.0) | RR-0004 |
