---
id: MRP-0004
title: Drop net8.0 target from ReadModel and upgrade held-back packages — merge readiness
mission: MB-0004@2
runbook: WR-cascade-dotnet@3
mission_runbook: none
mentorship: MP-MB-0004@2
mentorship_packs:
  - MP-cascade-core@3
resolutions:
  - RR-0005
readiness: merge-ready
pr: https://github.com/tsgenge/cascade/pull/41
risk_tier: high
created: 2026-12-08
review_outcome: accepted (RR-0005)
---

# MRP-0004: Drop net8.0 target from ReadModel and upgrade held-back packages — merge readiness

## Summary [core]

Merge-ready: all 9 ACs pass. `CascadeEsdm.ReadModel` now ships `net10.0` only (approved breaking change); `Microsoft.Extensions.*` 10.0.16→11.0.1, `System.Text.Json` 10.0.16→11.0.1, `AutoMapper` 16.3.0→17.0.0 — all latest stable, zero code changes, zero CRPs. Build 24 warnings (baseline 25, none new), 0 NU*, 559/559 tests, C-3/C-4 pack pipeline green, ReadModel nupkg `lib/net10.0/` only, vulnerability scan clean. Open risk: AutoMapper dual-license key still needed before production (pre-existing RR-0003 follow-up). Reviewer decision needed: accept / changes required / reject.

## 1. Scope-to-proof map [core]

| Acceptance property | Check | Evidence | Status |
|---|---|---|---|
| AC-1: No `net8.0` target remains anywhere in the repo; `CascadeEsdm.ReadModel` targets `net10.0` only | `grep -rn "net8.0" --include=*.csproj --include=*.props --include=*.slnx --exclude-dir=obj --exclude-dir=bin .` + csproj inspection | Grep returns nothing (exit 1); `src/read/CascadeEsdm.ReadModel/CascadeEsdm.ReadModel.csproj` line 3 `<TargetFrameworks>net10.0</TargetFrameworks>`; no `#if NET8_0`/`NET8_0_OR_GREATER` in `src/` | pass |
| AC-2: `Microsoft.Extensions.*` packages at latest stable 11.x, or recorded hold | csproj versions vs nuget.org flat container + nuspec TFM groups | All 6 packages at `11.0.1` (latest stable): DI.Abstractions, DependencyInjection, Hosting, Hosting.Abstractions, Logging.Abstractions, Options across 8 csproj files; nuspecs show netstandard2.0/2.1 + net462 + net10.0 + net11.0 assets — compatible with `netstandard2.1` infra and `net10.0` consumers | pass |
| AC-3: `System.Text.Json` (netstandard2.1 pin) at latest stable compatible with `netstandard2.1`, or recorded hold | `Directory.Build.props` pin vs nuget.org | `11.0.1` = latest stable; nuspec groups: net462, netstandard2.0, net10.0, net11.0 — netstandard2.0 asset serves netstandard2.1 target | pass |
| AC-4: `AutoMapper` at latest stable (17.x), or recorded hold/CRP deferral | `ReadModel.csproj` vs nuget.org; license check | `17.0.0` = latest stable; nuspec groups: net471, netstandard2.0, net10.0, net11.0; dual commercial/RPL-1.5 license unchanged from 16.3.0 accepted under RR-0003; no code changes required | pass |
| AC-5: `dotnet build --configuration Release` passes on clean restore, zero new warnings vs baseline (25 CS*, 0 NU*) | C-1 build + warning census | `dotnet build --configuration Release --no-incremental`: 0 errors, 24 warnings — all CS* first-party (CS0219×2, CS0618×20 lines→dedup, CS8600×4, CS8602×8, CS8603×4, CS8604×8, CS8618×2); count decreased because the net8.0 duplicate CS8618 is gone; grep `NU[0-9]` = 0 matches | pass |
| AC-6: `dotnet test --configuration Release --no-build` passes incl. Docker functional tests | C-2 | 559/559 passed: Contracts.UnitTests 124, EventExtractor.Tests 100, ReadModel.Tests 59, SharedKernel.UnitTests 13, WriteModel.Tests 263 (incl. Testcontainers functional tests; Docker 29.9.2) | pass |
| AC-7: `./build-local.ps1 -SkipTests` and `./build-local.ps1` pass; ReadModel nupkg net10.0-only | C-3, C-4; nupkg inspection | Both exit 0. `artifacts/CascadeEsdm.ReadModel.1.0.0-local.nupkg` entries: `CascadeEsdm.ReadModel.nuspec`, `lib/net10.0/CascadeEsdm.ReadModel.dll` — single TFM group | pass |
| AC-8: Docs updated per R-8: MP-cascade-core tech-stack line + WR-cascade-dotnet entry-gate reflect ReadModel exception; other stale refs fixed | Doc diffs + `docs/` sweep | `MP-cascade-core.md` v3 §1 tech-stack line notes ReadModel net10.0-only; `WR-cascade-dotnet.md` v3 §1 entry gate same; changelog rows cite MB-0004; `grep` over `docs/` + `README.md` finds no other stale TFM/version references | pass |
| AC-9: Zero NU190x vulnerability warnings | `dotnet list package --vulnerable --include-transitive` | All 25 projects report "no vulnerable packages given the current sources" | pass |

## 2. Verification bundle [core]

| Check | Command | Result | Output |
|---|---|---|---|
| C-1 | `dotnet build --configuration Release --no-incremental` | pass — 0 errors, 24 warnings | `/tmp/mb0004-build.log` |
| C-2 | `dotnet test --configuration Release --no-build` | pass — 559/559 | `/tmp/mb0004-test.log` |
| C-3 | `./build-local.ps1 -SkipTests` | pass — 9 packages packed, ReadModel net10.0-only | session log; `artifacts/` |
| C-4 | `./build-local.ps1` | pass — restore→build→559 tests→pack→local feed | `/tmp/mb0004-buildlocal.log` |
| vuln | `dotnet list package --vulnerable --include-transitive` | pass — clean | session output |
| assets | nuget.org flat-container nuspecs (8 packages) | pass — all required TFMs covered | `/tmp/*.nuspec` |

- **New tests added:** none — version/TFM-only change; existing suite is the verification.
- **Edge and failure cases covered:** Docker-backed functional tests (Testcontainers CosmosDb/Azurite/ServiceBus) exercised the upgraded Microsoft.Extensions.Hosting/DI stack end-to-end; pack path exercised `UseProjectReferences=false` against locally packed 11.x-dependent packages.
- **Property-style checks:** n/a.
- **Relevant logs:** `/tmp/mb0004-build.log`, `/tmp/mb0004-test.log`, `/tmp/mb0004-buildlocal.log` (local session temp; key outcomes quoted above).

## 3. Engineering hygiene evidence [core]

- **Lint / static analysis:** compiler warnings strictly decreased 25 → 24; zero NU*; no new warnings of any kind (verified by census of `--no-incremental` build log).
- **Complexity signals:** n/a — version strings and one TFM element only; no `.cs` changes.
- **Change coherence** (touch set matches scope): 13 files — 1 TFM edit, 9 version bumps across 8 csproj/props files, 3 governance/ASE doc updates (MP-cascade-core@3, WR-cascade-dotnet@3, MP-MB-0004@2), brief pointer sync (v2). All inside brief §3 in-scope list.
- **Style adherence:** in-place `Version="x.y.z"` bumps; no restructuring; `UseProjectReferences`/`$(CascadeVersion)` patterns untouched.

## 4. Rationale and trade-offs [core]

- **What was done:** removed `net8.0` from `CascadeEsdm.ReadModel.csproj`; bumped all MB-0003 net8.0-held packages to latest stable after verifying per-TFM nuspec assets; updated governance docs per R-8.
- **Why this approach:** checkpoint-ordered per brief §2 — TFM removal first (unblocks upgrades), then grouped version bumps with full pipeline verification; single change set after upfront nuspec verification of all 8 packages avoided per-group build cycles without reducing safety (build+test gate is the same).
- **Alternatives considered and why rejected:**
  - Per-group sequential bumps with build after each — rejected as slower with identical end-state verification (all assets pre-verified; single build+test covers the graph).
  - Holding packages at 10.x — rejected: nuspecs confirm netstandard2.0/2.1 assets exist for every required consumer TFM.
  - Keeping doc versions at 2 with unversioned edits — rejected: pack convention requires version bump + changelog row per content change; refreshed MP-MB-0004 and brief pointer to stay consistent.

## 5. Plan ledger [extend]

| Conceptual plan checkpoint | Executed | Divergence | Rationale / RR |
|---|---|---|---|
| 1. net8.0 removed; ReadModel net10.0-only; C-1/C-2 green | yes | none | — |
| 2. Asset check: latest stable + TFM assets confirmed | yes | none — all adopted, no holds | nuspec evidence in §2 |
| 3. Version edits applied; C-1 green, no new warnings | yes | none — 24 ≤ 25 baseline | — |
| 4. C-2 green incl. Docker functional tests | yes | none — 559/559 | — |
| 5. C-3 + C-4 green; nupkg single net10.0 asset group | yes | none | — |
| 6. Docs per R-8; evidence for MRP | yes | governance docs version-bumped 2→3 (convention) | recorded in CP-MB-0004 decisions |

## 6. Exploration archive [extend]

| Experiment / approach | Outcome | Key measurement | Pointer |
|---|---|---|---|
| Concurrent `dotnet build` during `dotnet test --no-build` | failed — file locks + mixed-assembly FileLoadException | 19 functional-test failures, all artifact | CP-MB-0004 dead ends |
| AutoMapper 16.3.0→17.0.0 without porting | succeeded — no API breaks hit | 559/559 tests, 0 code changes | this pack §1 AC-4 |

## 7. Machine-readable manifest [extend]

```yaml
evidence:
  - id: E-1
    type: test-run
    pointer: /tmp/mb0004-test.log
    access: internal
  - id: E-2
    type: log
    pointer: /tmp/mb0004-build.log
    access: internal
  - id: E-3
    type: log
    pointer: /tmp/mb0004-buildlocal.log
    access: internal
  - id: E-4
    type: scan
    pointer: artifacts/CascadeEsdm.ReadModel.1.0.0-local.nupkg
    access: internal
  - id: E-5
    type: scan
    pointer: nuget.org flat-container nuspecs (11.0.1 x6, STJ 11.0.1, AutoMapper 17.0.0)
    access: public
```

## 8. Audit trail [extend]

- **Mission Brief:** MB-0004@2
- **Workflow Runbook:** WR-cascade-dotnet@3
- **Mission Runbook:** none
- **Mentorship Packs:** MP-MB-0004@2, derived from MP-cascade-core@3
- **Resolution Records:** none this mission (RR-0003 relied on for AutoMapper license context only)
- **Consultation Request Packs raised:** none — no T-n trigger fired; no `.cs` changes required
- **Key tool outputs / logs / traces:** `/tmp/mb0004-build.log`, `/tmp/mb0004-test.log`, `/tmp/mb0004-buildlocal.log`; nuget.org flat-container version indexes + nuspecs

## 9. Risk and rollout plan [core]

- **Blast radius:** shipped `CascadeEsdm.ReadModel` compatibility surface — .NET 8 consumers can no longer use the package (approved breaking change). Dependency graph of all shipped packages that reference MS.Ext.*/STJ/AutoMapper moves to 11.x/17.x lines.
- **Backward compatibility:** intentional break for net8.0 consumers; all in-repo TFMs (`netstandard2.1`, `net10.0`) verified compatible via nuspec assets + full build/test/pack.
- **Rollout steps:** merge to develop → CI (`ci-cd.yml`) → publish via `publish-packages.yml` per existing flow. No workflow changes made.
- **Rollback plan:** revert the merge commit; packages are version-pinned so a revert restores the 10.x/16.3.0 graph exactly. Published package rollback would require a patch release — flag at publish time.
- **Open risks:** (1) AutoMapper dual license — register Community/commercial key before production deploy (log-only enforcement, unchanged from RR-0003); (2) external consumers on .NET 8 must retarget to .NET 10 before adopting next ReadModel release — communicate in release notes; (3) deferred majors remain out of scope (System.CommandLine 3.x, NSubstitute, FluentAssertions).

## 10. Compliance, access, and retention notes [extend]

- **Access control / redaction:** no secrets; all evidence is build/test output and public nuget.org metadata.
- **Data-handling constraints:** n/a.
- **Retention expectations:** mission artifacts under `ase/missions/MB-0004/` per repo convention.

## 11. Integration readiness and timing [extend]

- **Dependencies:** none new — all bumps are version strings on existing references; no new external dependencies (T-3 did not fire).
- **Compatibility notes:** `CascadeEsdm.ReadModel` nupkg now `net10.0`-only; all other packages unchanged in TFM surface. STJ 11.0.1 flows transitively to every netstandard2.1 consumer via the root pin.
- **Recommended sequencing:** land independently; no dependents blocked. CI will exercise `pr-validation.yml` on the PR.
- **Flags:** none.
