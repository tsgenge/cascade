---
id: MRP-0003
title: NuGet package upgrade — all dependencies to latest stable
mission: MB-0003@2
runbook: WR-cascade-dotnet@2
mission_runbook: none
mentorship: MP-MB-0003@1
mentorship_packs:
  - MP-cascade-core@2
resolutions: [RR-0002, RR-0003, RR-0004]
readiness: code-complete
pr: https://github.com/tsgenge/cascade/pull/39
risk_tier: medium
created: 2026-12-08
review_outcome: pending
---

# MRP-0003: NuGet package upgrade — all dependencies to latest stable

## Summary [core]

Code-complete pending human review. All 9 acceptance properties pass (AC-3 with the RR-0004-approved Newtonsoft.Json exception): every external reference is at latest stable or carries a recorded skip/deferral rationale; `dotnet build` clean with **zero NU\* warnings** (baseline 44) and **zero vulnerable packages** repo-wide (baseline AutoMapper ×3 + SSH.NET ×2 advisories); 559/559 tests green incl. Docker functional tests; `build-local.ps1 -SkipTests` and full `build-local.ps1` green. Three consults resolved by Tim Genge (RR-0002/0003/0004). Open item for reviewer: AutoMapper license-key registration before production ship (enforcement is log-only; Community edition free <$5M revenue).

## 1. Scope-to-proof map [core]

| Acceptance property | Check | Evidence | Status |
|---|---|---|---|
| AC-1: Every external `PackageReference` at latest stable, or recorded skip reason | Inventory table vs nuget.org flat container + nuspec license/TFM checks | CP-MB-0003 inventory table; skips: FluentAssertions (commercial license, brief-mandated), Microsoft.Extensions.\*/STJ 10.0.16 (11.x lacks net8.0 assets → new TFM warnings), NSubstitute 5.3.0 (AutoFixture `<6.0.0` constraint), System.CommandLine 2.0.16 + AutoMapper 16.3.0 (RR-0002/RR-0003 deferrals of 3.0.1/17.0.0), already-latest: AutoFixture 4.18.1, DistributedLock.Azure 1.0.2, System.ComponentModel.Annotations 5.0.0 | pass |
| AC-2: `FluentAssertions` remains at `6.12.0` | Inspect `tests/Directory.Build.props` | `<PackageReference Include="FluentAssertions" Version="6.12.0" />` unchanged | pass |
| AC-3: No new external `PackageReference`; internal `CascadeEsdm.*` versions unchanged | Diff review of all csproj/props | One approved exception: `Newtonsoft.Json` 13.0.4 added to `Storage.CosmosDb` per RR-0004 (T-3 consult, human-approved). All `$(CascadeVersion)` refs untouched; hardcoded `1.0.116` consumer-fixture pins investigated and deliberately left (CP-MB-0003) | partial (approved exception) |
| AC-4: `dotnet build --configuration Release` passes on clean restore | C-1 | Clean rebuild after `dotnet clean`: 0 errors, 25 warnings (all first-party CS\*), 0 NU\* | pass |
| AC-5: `dotnet test --configuration Release --no-build` passes incl. testcontainer functional tests | C-2 | 559/559 passed (SharedKernel 13, Contracts 124, EventExtractor 100, ReadModel 59, WriteModel 263 incl. Cosmos/ASB/Azurite functional); Docker 29.9.2 confirmed | pass |
| AC-6: `./build-local.ps1 -SkipTests` and `./build-local.ps1` pass incl. `UseProjectReferences=false` pack path | C-3 + C-4 | Both green; 9 packages pack in dependency order; WriteModel pack invoked the ported `cascade-extract-events` CLI successfully | pass |
| AC-7: Old→new version mapping with license notes recorded | Inventory table | CP-MB-0003 §"Inventory and version mapping" + §5 below | pass |
| AC-8: Zero vulnerability warnings — `dotnet list package --vulnerable --include-transitive` clean, no NU190x | Vulnerability scan + build log | Post-upgrade scan: every project "has no vulnerable packages"; build log grep `warning NU` = 0 matches. SSH.NET resolved transitively via Testcontainers 4.17.0; AutoMapper resolved via 16.3.0 | pass |
| AC-9: All NU\* build warnings resolved or justified — target 100% elimination | Clean-build log grep | Baseline 44 NU\* (38 NU1903 + 6 NU1504) → **0 NU\***; NU1504 fixed by removing duplicate `xunit.runner.visualstudio` in ReadModel.Tests; total warnings 47 → 25 (remaining are first-party CS\*, out of scope) | pass |

## 2. Verification bundle [core]

| Check | Command | Result | Output |
|---|---|---|---|
| C-1 | `dotnet build --configuration Release` (after `dotnet clean`) | 0 errors, 25 warnings (CS\* only), 0 NU\* | `/tmp/mb0003/final-build.log` |
| C-2 | `dotnet test --configuration Release --no-build` | 559 passed / 0 failed across 5 test projects; Docker functional tests ran (not skipped) | terminal |
| C-3 | `./build-local.ps1 -SkipTests` | Green — restore + pack ×9 in dependency order, `UseProjectReferences=false`/`CascadeVersion` path | terminal / `artifacts/*.nupkg` |
| C-4 | `./build-local.ps1` | Green — restore → build → test (559) → pack ×9 | terminal |
| AC-8 scan | `dotnet list package --vulnerable --include-transitive` | All 25 projects: no vulnerable packages | terminal |
| CLI smoke | `EventExtractor.dll --help` + real extraction run on TestDomain | Exit 0; 6 event files extracted; identical argument surface | terminal |

- **New tests added:** none (mission is version-string + approved port changes only).
- **Edge and failure cases covered:** Cosmos functional tests exercise the new Newtonsoft.Json dependency at runtime (19 previously-failing tests now pass); EventExtractor pack path exercises ported CLI inside `build-local.ps1`.
- **Property-style checks:** n/a.
- **Relevant logs:** `dotnet list package --vulnerative` output; clean-build warning census (NU\* = 0); Testcontainers emulator runs for Cosmos/ASB/Azurite.

## 3. Engineering hygiene evidence [core]

- **Lint / static analysis:** compiler warnings strictly decreased 47 → 25; zero NU\*; no new warnings of any kind introduced (net8.0 TFM-support warnings avoided by holding .NET-11-line packages at 10.0.16).
- **Complexity signals:** only `Program.cs` (CLI port) and `ReadModelBuilderExtensions.cs` + 3 test files (`ILoggerFactory` arg) changed in `.cs`; all other changes are version strings.
- **Change coherence:** touch set = 3 `Directory.Build.props`-level + 18 csproj/props files + 4 `.cs` files (all CRP-approved) + mission artifacts. Matches scope.
- **Style adherence:** version bumps in place; no `Directory.Packages.props` introduced; `$(CascadeVersion)` pattern preserved (R-7 verified by C-3 pack path); Contracts still referenced explicitly only by SharedKernel.Abstractions (R-9, verified in packed nuspecs during C-3).

## 4. Rationale and trade-offs [core]

- **What was done:** upgraded ~30 external package references to latest stable (or latest compatible) across src/tests/props; resolved 3 decision boundaries via CRP/RR; ported two call-site surfaces minimally.
- **Why this approach:** small risk-ordered groups with build verification; holds recorded where latest stable conflicts with hard constraints (net8.0 TFM assets, AutoFixture constraint, commercial licensing).
- **Alternatives considered and why rejected:** NSubstitute 6.2.0 (NU1608 vs AutoFixture `<6.0.0`); Microsoft.Extensions.\*/STJ/Channels at 11.x (net8.0 TFM warnings — Channels kept at 11.0.1 since no net8.0 consumer); AutoMapper 17.0.0/System.CommandLine 3.0.1 (deferred per RR for TFM/API-generation reasons); `AzureCosmosDisableNewtonsoftJsonCheck` bypass (rejected — silences check, not runtime need); test-only Newtonsoft ref and Test.Sdk 17.x hold (rejected per RR-0004).

## 5. Plan ledger [extend]

| Conceptual plan checkpoint | Executed | Divergence | Rationale / RR |
|---|---|---|---|
| 1. Inventory complete: every external ref with latest stable + license; skips justified | Yes | none | CP-MB-0003 inventory table |
| 2. All approved version edits applied; C-1 green | Yes | none | — |
| 3. C-2 green incl. Docker functional; C-3 green | Yes | C-2 initially failed (19 Cosmos tests) | Newtonsoft.Json runtime dep exposed by Test.Sdk 18.x → CRP-0004/RR-0004; re-run green |
| 4. C-4 green; version mapping + skip rationale captured | Yes | none | this pack + CP-MB-0003 |

## 6. Exploration archive [extend]

| Experiment / approach | Outcome | Key measurement | Pointer |
|---|---|---|---|
| NSubstitute 6.2.0 | Failed — NU1608 constraint violation | AutoFixture.AutoNSubstitute `<6.0.0` | CP dead ends |
| Microsoft.Extensions.\*/STJ 11.0.1 | Failed — new net8.0 TFM-support warnings | ReadModel net8.0 target | CP dead ends |
| Cosmos bypass property only | Failed — runtime FileNotFoundException persisted | 19 test failures | CRP-0004 evidence |
| System.CommandLine 2.0.16 API inspection | Confirmed stable line = classic API (SetAction/ParseResult.GetValue), NOT the beta4-era API | nupkg XML doc analysis | RR-0002 |

## 7. Machine-readable manifest [extend]

```yaml
evidence:
  - id: E-1
    type: test-run
    pointer: terminal — dotnet test 559/559 (C-2 and inside C-4)
  - id: E-2
    type: scan
    pointer: terminal — dotnet list package --vulnerable --include-transitive (all clean)
  - id: E-3
    type: log
    pointer: /tmp/mb0003/final-build.log — clean rebuild, 0 NU*, 25 CS* warnings
  - id: E-4
    type: test-run
    pointer: terminal — build-local.ps1 -SkipTests and build-local.ps1 (C-3/C-4 green, 9 nupkgs)
  - id: E-5
    type: log
    pointer: ase/missions/MB-0003/continuity/CP-MB-0003.md — inventory + decision log
```

## 8. Audit trail [extend]

- **Mission Brief:** MB-0003@2
- **Workflow Runbook:** WR-cascade-dotnet@2
- **Mission Runbook:** none
- **Mentorship Packs:** MP-MB-0003@1, derived from MP-cascade-core@2
- **Resolution Records:** RR-0002, RR-0003, RR-0004
- **Consultation Request Packs raised:** CRP-0002, CRP-0003, CRP-0004 (all resolved)
- **Key tool outputs / logs / traces:** nuget.org flatcontainer + nuspec audits; GHSA-6vhm-j9h7-f9gh/GHSA-gpwp-5797-mjff/GHSA-rvv3-g6hj-g44x advisories; AutoMapper v15 release notes + licensing FAQ; System.CommandLine 2.0.16/3.0.1 nupkg API inspection; baseline-vs-current `project.assets.json` Newtonsoft comparison.

## 9. Risk and rollout plan [core]

- **Blast radius:** repo-wide dependency graph; shipped nuspecs gain/refresh dependencies (Newtonsoft.Json new on Storage.CosmosDb; AutoMapper 16.3.0 dual-licensed on ReadModel; System.CommandLine 2.0.16 on EventExtractor).
- **Backward compatibility:** public API unchanged; EventExtractor CLI argument surface identical (verified); AutoMapper mapping behavior covered by ReadModel.Tests (59) — all green. netstandard2.1 consumers get STJ 10.0.16 / MS.Ext 10.0.16 (still newer than the 8.x/10.0.3 baselines).
- **Rollout steps:** merge to develop; publish flow unchanged (`publish-packages.yml` untouched).
- **Rollback plan:** single revert of the commit set restores all prior versions; no persisted/wire format changes (T-1 not triggered — serialization code untouched; STJ held at 10.x partly for this caution).
- **Open risks:** (1) AutoMapper dual license — register Community/commercial key before production deploy (log-only enforcement, no runtime break); (2) deferred majors (System.CommandLine 3.x, AutoMapper 17.x, .NET-11-line packages) need revisiting when ReadModel's net8.0 target or API generations allow; (3) NU\* = 0 achieved, but first-party CS\* warnings (25) remain — pre-existing, out of scope.

## 10. Compliance, access, and retention notes [extend]

- **Access control / redaction:** no secrets; license check performed per package on nuget.org/nuspecs (recorded in CP-MB-0003).
- **Data-handling constraints:** n/a.
- **Retention expectations:** n/a.

## 11. Integration readiness and timing [extend]

- **Dependencies:** none beyond NuGet restore; Docker required for functional tests (verified available).
- **Compatibility notes:** `CascadeEsdm.ReadModel` keeps `net8.0;net10.0` — the binding constraint that held several packages at 10.x/16.3.0.
- **Recommended sequencing:** merge after review; no dependent-repo coordination needed (package versions unpublished).
- **Flags:** AutoMapper license-key registration is a pre-production follow-up owned by Tim Genge.
